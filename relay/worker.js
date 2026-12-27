// R.B.I. BASEBALL SEASON - the relay. A Cloudflare Worker with one Durable Object for each room (SQLite storage, WebSocket hibernation).
// It speaks protocol 1 exactly like the server inside the game (src/Net/RoomServer.cs); whoever changes one changes the other and lets the same test program (RoomTest) loose on both.
//
// What costs something on the free plan, and what is done about it: 20 messages from players = 1 request; "ping" is answered without waking anybody (setWebSocketAutoResponse);
// one entry of a season = one row written (the key is the row number, no index); a room nobody talks in sleeps (hibernation) and is woken with everybody still connected, so nothing that matters
// lives only in memory: who a connection belongs to is in its attachment, all the rest in the tables.
import { DurableObject } from "cloudflare:workers";

const HELLO = 1, HAVE = 2, PUSH = 3, SEND = 4, STATUS = 5, ADMIN = 6, WELCOME = 65, ENTRIES = 66, ACK = 67, FROM = 68, MEMBER = 69, ERROR = 70, CLOSED = 71;
const MAX_ENTRY = 4096, MAX_SEND = 65536, MAX_MESSAGE = 131072, MAX_MEMBERS = 26, MAX_ENTRIES = 6000, MAX_ROOM = 8 << 20, MAX_SOCKETS = 64;
const BATCH = 60000, HELPING = 524288;              // bytes in one ENTRIES message, and in all answers to one HAVE
const HOUR = 3600000, GAME_LIFE = 24 * HOUR, LEAGUE_LIFE = 400 * 24 * HOUR, HELLO_TIME = 10000, SILENT = 75000, SEAT = 65536;
const LETTERS = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

/** The last letter of a code follows from the others: wrong codes never wake a room. */
function good(code) {
  if (code.length !== 6 && code.length !== 8) return false;
  const n = code.length - 1; let c = n;
  for (let i = 0; i <= n; i++) { const v = LETTERS.indexOf(code[i]); if (v < 0) return false; if (i < n) c += (i + 2) * v; }
  return LETTERS[c % 31] === code[n];
}
const say = (status, text) => new Response(text + "\n", { status, headers: { "content-type": "text/plain; charset=utf-8" } });

export default {
  async fetch(request, env) {
    const path = new URL(request.url).pathname;
    if (path === "/") return say(200, "R.B.I. Baseball relay, protocol 1: it is running.");
    if (path === "/update" || path === "/update/finish" || /^\/update\/[0-9a-f]{64}$/.test(path)) {
      if (request.headers.get("Origin")) return say(403, "This address is for the game, not for web pages.");
      if (env.RELAY_KEY && request.headers.get("X-Relay-Key") !== env.RELAY_KEY) return say(403, "THIS RELAY ASKS FOR A KEY");
      if (!env.PUBLISH_KEY) return say(404, "UPDATES ARE NOT SET UP HERE");
      try { return await env.ROOMS.get(env.ROOMS.idFromName("update")).fetch(request); } catch (e) { return say(503, "The relay has reached a limit. Please try again later."); }
    }
    const m = /^\/room\/([A-Z2-9]{6,8})$/.exec(path);
    if (!m || !good(m[1])) return say(404, "There is nothing here.");
    if (request.method !== "GET" || (request.headers.get("Upgrade") || "").toLowerCase() !== "websocket") return say(426, "This address is for the game.");
    if (request.headers.get("Origin")) return say(403, "This address is for the game, not for web pages.");
    try { return await env.ROOMS.get(env.ROOMS.idFromName(m[1])).fetch(request); }
    catch (e) { return say(503, "The relay has reached a limit. Please try again later."); }       // the free plan's daily limits show up here
  }
};

/** Something in a message that does not fit: the connection is closed. */
class Bad extends Error { }

class Reader {
  constructor(buffer) { this.b = new Uint8Array(buffer); this.p = 0; }
  has(n) { if (n > this.b.length - this.p) throw new Bad("SHORT MESSAGE"); }
  u8() { this.has(1); return this.b[this.p++]; }
  u16() { this.has(2); return this.b[this.p++] | this.b[this.p++] << 8; }
  u32() { this.has(4); const b = this.b, p = this.p; this.p += 4; return (b[p] | b[p + 1] << 8 | b[p + 2] << 16 | b[p + 3] << 24) >>> 0; }
  raw(n) { this.has(n); this.p += n; return this.b.subarray(this.p - n, this.p); }
  blob() { return this.raw(this.u32()); }
  str(max) { const n = this.u16(); if (n > max * 4) throw new Bad("LONG TEXT"); const s = new TextDecoder().decode(this.raw(n)); if (s.length > max) throw new Bad("LONG TEXT"); return s; }
  end() { if (this.p !== this.b.length) throw new Bad("LONG MESSAGE"); }
}
class Writer {
  constructor(type, room = 256) { this.b = new Uint8Array(room); this.n = 0; this.u8(type); }
  room(k) { if (this.n + k > this.b.length) { const b = new Uint8Array(Math.max(this.n + k, this.b.length * 2)); b.set(this.b.subarray(0, this.n)); this.b = b; } }
  u8(v) { this.room(1); this.b[this.n++] = v; return this; }
  u16(v) { return this.u8(v & 255).u8(v >> 8 & 255); }
  u32(v) { return this.u16(v & 65535).u16(v >>> 16); }
  raw(a) { this.room(a.length); this.b.set(a, this.n); this.n += a.length; return this; }
  blob(a) { return this.u32(a.length).raw(a); }
  str(s) { const a = new TextEncoder().encode(s); return this.u16(a.length).raw(a); }
  done() { return this.b.slice(0, this.n).buffer; }
}

/** SHA-256 in one go. crypto.subtle would make us wait, and other messages could come in between. */
function sha256(data) {
  if (!sha256.k) { const k = [], h = [], f = x => (x - Math.floor(x)) * 4294967296 >>> 0; for (let n = 2; k.length < 64; n++) { let prime = true; for (let i = 2; i * i <= n; i++) if (n % i === 0) { prime = false; break; } if (prime) { if (h.length < 8) h.push(f(Math.sqrt(n))); k.push(f(Math.cbrt(n))); } } sha256.k = k; sha256.h = h; }
  const n = data.length, m = new Uint8Array((n + 72 >> 6) << 6), v = new DataView(m.buffer), w = new Int32Array(64), h = sha256.h.slice(), r = (x, s) => x >>> s | x << 32 - s;
  m.set(data); m[n] = 128; v.setUint32(m.length - 4, n * 8);
  for (let p = 0; p < m.length; p += 64) {
    for (let i = 0; i < 64; i++) w[i] = i < 16 ? v.getInt32(p + i * 4) : w[i - 16] + (r(w[i - 15], 7) ^ r(w[i - 15], 18) ^ w[i - 15] >>> 3) + w[i - 7] + (r(w[i - 2], 17) ^ r(w[i - 2], 19) ^ w[i - 2] >>> 10);
    let [a, b, c, d, e, f, g, q] = h;
    for (let i = 0; i < 64; i++) { const t = q + (r(e, 6) ^ r(e, 11) ^ r(e, 25)) + (e & f ^ ~e & g) + sha256.k[i] + w[i] | 0, u = (r(a, 2) ^ r(a, 13) ^ r(a, 22)) + (a & b ^ a & c ^ b & c) | 0; q = g; g = f; f = e; e = d + t | 0; d = c; c = b; b = a; a = t + u | 0; }
    [a, b, c, d, e, f, g, q].forEach((x, i) => { h[i] = h[i] + x | 0; });
  }
  return h.map(x => (x >>> 0).toString(16).padStart(8, "0")).join("");
}

function clean(s, max, name) {
  let t = "";
  for (let c of s) { if (c >= "a" && c <= "z") c = c.toUpperCase(); if (c < " " || c > "~" || name && !/^[A-Z0-9 .'-]$/.test(c) || c === " " && (t === "" || t.endsWith(" "))) continue; if (t.length < max) t += c; }
  return t.trimEnd();
}
/** Running check number over the entries of a log (32 bit FNV-1a, two length bytes before each entry). */
function chain(h, e) { h = Math.imul(h ^ e.length & 255, 16777619); h = Math.imul(h ^ e.length >> 8, 16777619); for (let i = 0; i < e.length; i++) h = Math.imul(h ^ e[i], 16777619); return h >>> 0; }
const same = (a, b) => { if (a.length !== b.length) return false; for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) return false; return true; };
const packed = (type, author, first, list) => { let n = 16; for (const e of list) n += 4 + e.length; const w = new Writer(type, n).u8(author).u32(first).u16(list.length); for (const e of list) w.blob(e); return w.done(); };

/**
 * One room. Attachment of a connection: m member number (-1 has not said HELLO yet, -2 on its way out), n name, s status, t since when, l a league (8 letters), a the address it comes from (only until WELCOME).
 * Tables: room (one row), member (id, hash of the secret, name, free = released), log (k = member * 65536 + number of the entry; size and chk run along, so that one row tells all about a log).
 */
export class Room extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env); this.sql = ctx.storage.sql; this.room = undefined; this.pace = new WeakMap(); this.swept = 0;
    ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair("ping", "pong"));
  }

  async fetch(request) {
    const path = new URL(request.url).pathname; if (path.startsWith("/update")) return this.depot(request, path.slice(8));
    this.sweep(true); if (this.ctx.getWebSockets().length >= MAX_SOCKETS) return say(503, "Too many connections.");
    const [client, server] = Object.values(new WebSocketPair());
    this.ctx.acceptWebSocket(server);
    server.serializeAttachment({ m: -1, t: Date.now(), l: new URL(request.url).pathname.length === 14, a: (request.headers.get("CF-Connecting-IP") || "").slice(0, 45) });
    const p = { tokens: 400, at: Date.now(), timer: setTimeout(() => this.sweep(true), HELLO_TIME + 200) }; this.pace.set(server, p);
    return new Response(null, { status: 101, webSocket: client });
  }

  // ---- updates of the game. They lie in one object of the same class with the name "update" (no code of a room looks like that), in tables of its own.
  /**
   * GET /update: the signed list of the published release; GET /update/<sha256>: one of its files. The publisher: PUT /update with a new list (answer: the files that are missing), PUT /update/<sha256> each of them,
   * POST /update/finish. No password is needed: a list must carry the publisher's signature (PUBLISH_KEY, RSA modulus) and a higher number, and only files that such a list names are taken.
   */
  async depot(request, what) {
    const sql = this.sql, how = request.method, text = b => new TextDecoder().decode(b);
    sql.exec("CREATE TABLE IF NOT EXISTS release (id INTEGER PRIMARY KEY, number INTEGER, body BLOB); CREATE TABLE IF NOT EXISTS whole (hash TEXT PRIMARY KEY, size INTEGER); CREATE TABLE IF NOT EXISTS part (hash TEXT, n INTEGER, data BLOB, PRIMARY KEY (hash, n))");
    const list = id => sql.exec("SELECT number, body FROM release WHERE id = ?", id).toArray()[0];                          // 0: published, 1: on its way
    const files = r => text(new Uint8Array(r.body)).split("\n").filter(l => l.startsWith("file ")).map(l => ({ hash: l.split(" ")[1], size: +l.split(" ")[2] }));
    const there = h => sql.exec("SELECT size FROM whole WHERE hash = ?", h).toArray()[0], missing = r => [...new Set(files(r).map(f => f.hash))].filter(h => !there(h));
    if (how === "GET") {
      if (what === "") { const r = list(0); return r ? new Response(r.body, { headers: { "content-type": "application/octet-stream", "cache-control": "no-store" } }) : say(404, "NOTHING PUBLISHED YET"); }
      if (!there(what)) return say(404, "NO SUCH FILE"); let n = 0;
      return new Response(new ReadableStream({ pull(c) { const p = sql.exec("SELECT data FROM part WHERE hash = ? AND n = ?", what, n++).toArray()[0]; if (p) c.enqueue(new Uint8Array(p.data)); else c.close(); } }), { headers: { "content-type": "application/octet-stream", "cache-control": "no-store" } });
    }
    if (how === "PUT" && what === "") {
      if (!(+request.headers.get("content-length") <= 65536)) return say(413, "THE LIST IS TOO LONG"); const raw = new Uint8Array(await request.arrayBuffer()), k = raw.indexOf(10); let ok = false;
      try { const url = s => s.replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, ""), rsa = { name: "RSASSA-PKCS1-v1_5", hash: "SHA-256" }, key = await crypto.subtle.importKey("jwk", { kty: "RSA", n: url(this.env.PUBLISH_KEY), e: "AQAB" }, rsa, false, ["verify"]); ok = k > 0 && await crypto.subtle.verify(rsa.name, key, Uint8Array.from(atob(text(raw.subarray(0, k)).trim()), c => c.charCodeAt(0)), raw.subarray(k + 1)); } catch (e) { }
      if (!ok) return say(403, "THE SIGNATURE IS WRONG"); const m = /^RBI-UPDATE 1\nnumber (\d{1,9})\n/.exec(text(raw.subarray(k + 1))), live = list(0); if (!m) return say(400, "THIS IS NOT A RELEASE"); if (live && +m[1] <= live.number) return say(409, "VERSION " + live.number + " IS PUBLISHED ALREADY");
      sql.exec("INSERT OR REPLACE INTO release VALUES (1, ?, ?)", +m[1], raw.slice().buffer); return say(200, missing(list(1)).join("\n"));
    }
    const next = list(1); if (!next) return say(404, "NO RELEASE IS ON ITS WAY");
    if (how === "PUT" && what !== "finish") {
      const f = files(next).find(f => f.hash === what); if (!f || f.size > 64 << 20 || +request.headers.get("content-length") !== f.size) return say(403, "THIS FILE IS NOT PART OF THE RELEASE"); if (there(what)) return say(200, "THERE ALREADY");
      const b = await request.arrayBuffer(), h = [...new Uint8Array(await crypto.subtle.digest("SHA-256", b))].map(x => x.toString(16).padStart(2, "0")).join(""); if (h !== what) return say(400, "THE FILE WAS DAMAGED ON ITS WAY");
      this.ctx.storage.transactionSync(() => { sql.exec("DELETE FROM part WHERE hash = ?", what); for (let p = 0, n = 0; p < b.byteLength; p += 1 << 20) sql.exec("INSERT INTO part VALUES (?, ?, ?)", what, n++, b.slice(p, p + (1 << 20))); sql.exec("INSERT INTO whole VALUES (?, ?)", what, f.size); });
      return say(200, "OK");
    }
    if (how === "POST" && what === "finish") {
      if (missing(next).length) return say(409, "FILES ARE STILL MISSING"); const keep = new Set(files(next).map(f => f.hash));
      this.ctx.storage.transactionSync(() => {
        sql.exec("INSERT OR REPLACE INTO release SELECT 0, number, body FROM release WHERE id = 1"); sql.exec("DELETE FROM release WHERE id = 1");
        for (const w of sql.exec("SELECT hash FROM whole").toArray()) if (!keep.has(w.hash)) { sql.exec("DELETE FROM part WHERE hash = ?", w.hash); sql.exec("DELETE FROM whole WHERE hash = ?", w.hash); }
      });
      return say(200, "PUBLISHED");
    }
    return say(405, "NOT LIKE THIS");
  }

  webSocketMessage(ws, data) {
    const a = ws.deserializeAttachment(); if (!a || a.m === -2) return;
    let p = this.pace.get(ws); const now = Date.now(); if (!p) this.pace.set(ws, p = { tokens: 400, at: now });
    p.tokens = Math.min(400, p.tokens + (now - p.at) * 0.2); p.at = now; if (--p.tokens < 0) return this.refuse(ws, a, 8, "TOO MANY MESSAGES");      // 200 a second
    if (typeof data === "string") { if (data === "ping") ws.send("pong"); else this.refuse(ws, a, 9, "TEXT MESSAGE"); return; }
    if (data.byteLength > MAX_MESSAGE) return this.refuse(ws, a, 6, "MESSAGE TOO BIG");
    try {
      const r = new Reader(data), type = r.u8();
      if (type === HELLO && a.m === -1) { clearTimeout(p.timer); this.hello(ws, a, r); }
      else if (a.m < 0) throw new Bad("NO HELLO YET");
      else if (type === SEND) this.pass(ws, a, r);
      else if (type === STATUS) { a.s = clean(r.str(160), 40, false); r.end(); ws.serializeAttachment(a); this.tell(a.m, a.n, 1, a.s, ws); }
      else if (type === HAVE) this.have(ws, a, r);
      else if (type === PUSH) this.push(ws, a, r);
      else if (type === ADMIN) return this.admin(ws, a, r);
      else throw new Bad("UNKNOWN MESSAGE");
    } catch (e) { if (e instanceof Bad) this.refuse(ws, a, 9, e.message); else { this.room = undefined; this.refuse(ws, a, 8, "THE RELAY HAS REACHED A LIMIT"); } }       // storage says no: the free plan's rows for today are used up
    if (now - this.swept > 30000) this.sweep(false);
  }
  webSocketClose(ws) { this.leave(ws); this.shut(ws, 1000, ""); }
  webSocketError(ws) { this.leave(ws); }

  // ---- who is here
  live() { const l = []; for (const ws of this.ctx.getWebSockets()) { const a = ws.deserializeAttachment(); if (a && a.m >= 0) l.push([ws, a]); } return l; }
  put(ws, data) { try { ws.send(data); } catch (e) { } }
  shut(ws, code, text) { try { ws.close(code, text); } catch (e) { try { ws.close(); } catch (f) { } } }
  error(ws, code, text) { this.put(ws, new Writer(ERROR).u8(code).str(text).done()); }
  refuse(ws, a, code, text) { this.error(ws, code, text); this.leave(ws); this.shut(ws, 1008, text.slice(0, 60)); }
  tell(id, name, online, status, but) { const m = new Writer(MEMBER).u8(id).str(name).u8(online).str(status).done(); for (const [ws] of this.live()) if (ws !== but) this.put(ws, m); }
  leave(ws) {
    const a = ws.deserializeAttachment(), p = this.pace.get(ws); if (p) clearTimeout(p.timer); if (a && a.m === -2) return; try { ws.serializeAttachment({ m: -2 }); } catch (e) { } if (a && a.m < 0) return;
    const rest = this.live().filter(x => x[0] !== ws), away = m => { if (!rest.some(x => x[1].m === m.id)) this.tell(m.id, m.name, 0, "", ws); };
    if (a) away({ id: a.m, name: a.n }); else try { const room = this.load(); if (room) room.members.forEach(away); } catch (e) { }          // the note about who this was can be lost with the connection: then everybody who is not here is reported away
    if (!rest.length) try { this.visited(); } catch (e) { }
  }
  /** Connections that never said who they are, and those whose PC has gone without a word (they send "ping" every 25 seconds). */
  sweep(young) {
    const now = this.swept = Date.now();
    for (const ws of this.ctx.getWebSockets()) {
      const a = ws.deserializeAttachment(); if (!a || a.m === -2) continue;
      if (a.m === -1) { if (now - a.t >= HELLO_TIME) this.refuse(ws, a, 9, "NO HELLO"); continue; }
      const d = this.ctx.getWebSocketAutoResponseTimestamp(ws), p = this.pace.get(ws); if (now - Math.max(a.t, d ? d.getTime() : 0, p ? p.at : 0) > SILENT) { this.leave(ws); this.shut(ws, 1001, "silent"); }
    }
  }

  // ---- the room and its tables
  load() {
    if (this.room !== undefined) return this.room; const sql = this.sql;
    if (!sql.exec("SELECT name FROM sqlite_master WHERE type = 'table' AND name = 'room'").toArray().length) return this.room = null;
    const r = sql.exec("SELECT league, locked, seen FROM room").toArray()[0]; if (!r) return this.room = null;
    const room = { league: r.league === 1, locked: r.locked === 1, seen: r.seen, members: [] };
    for (const m of sql.exec("SELECT id, hash, name, free FROM member ORDER BY id").toArray()) {
      const e = sql.exec("SELECT k, size, chk FROM log WHERE k >= ? AND k < ? ORDER BY k DESC LIMIT 1", m.id * SEAT, (m.id + 1) * SEAT).toArray()[0];
      room.members.push({ id: m.id, hash: m.hash, name: m.name, free: m.free === 1, count: e ? e.k % SEAT + 1 : 0, size: e ? e.size : 0, chk: e ? e.chk : 2166136261 });
    }
    return this.room = room;
  }
  /** Somebody was here. An exhibition room is deleted a day after the last visit (its alarm is that day), a league after 400 (its alarm looks at the date in the table; written once a day at most). */
  visited() {
    const room = this.load(), now = Date.now(); if (!room) return;
    if (!room.league) this.ctx.storage.setAlarm(now + GAME_LIFE); else if (now - room.seen > 24 * HOUR) { this.sql.exec("UPDATE room SET seen = ?", now); room.seen = now; }
  }
  async alarm() {
    this.sweep(false); const room = this.load(), now = Date.now(); if (!room) return;
    if (this.live().length) { this.visited(); if (room.league) await this.ctx.storage.setAlarm(now + LEAGUE_LIFE); }
    else if (!room.league || now >= room.seen + LEAGUE_LIFE) await this.wipe(); else await this.ctx.storage.setAlarm(room.seen + LEAGUE_LIFE);
  }
  async wipe() { this.room = null; await this.ctx.storage.deleteAlarm(); await this.ctx.storage.deleteAll(); this.room = undefined; }

  // ---- messages
  hello(ws, a, r) {
    if (r.u8() !== 1) return this.refuse(ws, a, 7, "PROTOCOL 1 IS SPOKEN HERE");
    const mode = r.u8(), kind = r.u8(), secret = r.blob(), wish = clean(r.str(64), 16, true) || "PLAYER"; r.str(64); const key = r.str(64); r.end();
    if (mode > 2 || kind > 1 || secret.length !== 16 || (kind === 1) !== a.l) throw new Bad("WRONG HELLO");
    if (this.env.RELAY_KEY && key !== this.env.RELAY_KEY) return this.refuse(ws, a, 9, "THIS RELAY ASKS FOR A KEY");
    const sql = this.sql, hash = sha256(secret), now = Date.now(); this.sweep(false); let room = this.load(), me = room && room.members.find(m => m.hash === hash);
    if (!room) {
      if (mode !== 1) return this.refuse(ws, a, 1, "NO SUCH ROOM");
      this.ctx.storage.transactionSync(() => {
        sql.exec("CREATE TABLE room (id INTEGER PRIMARY KEY, league INTEGER, locked INTEGER, seen INTEGER); CREATE TABLE member (id INTEGER PRIMARY KEY, hash TEXT, name TEXT, free INTEGER); CREATE TABLE log (k INTEGER PRIMARY KEY, size INTEGER, chk INTEGER, data BLOB)");
        sql.exec("INSERT INTO room VALUES (0, ?, 0, ?)", kind, now); sql.exec("INSERT INTO member VALUES (0, ?, ?, 0)", hash, wish);
      });
      this.room = undefined; room = this.load(); me = room.members[0]; if (room.league) this.ctx.storage.setAlarm(now + LEAGUE_LIFE);
    } else {
      if (mode === 1 && (!me || me.id !== 0)) return this.refuse(ws, a, 2, "ROOM EXISTS");
      if (!me && mode === 2) return this.refuse(ws, a, 9, "YOU ARE NOT A MEMBER ANY MORE");
      if (!me) {
        me = room.members.find(m => m.free && m.name === wish);                                  // released by the creator: whoever comes with the name has the place
        if (!me && room.locked) return this.refuse(ws, a, 4, "LOCKED");
        if (!me && !room.league && room.members.length === 2 && !this.live().some(x => x[1].m === 1)) me = room.members[1];       // a guest who has gone makes room for the next one
        if (me) { sql.exec("UPDATE member SET hash = ?, free = 0 WHERE id = ?", hash, me.id); me.hash = hash; me.free = false; }
        else {
          if (room.members.length >= (room.league ? MAX_MEMBERS : 2)) return this.refuse(ws, a, 3, "FULL");
          me = { id: room.members.length, hash, name: this.unique(room, wish, -1), free: false, count: 0, size: 0, chk: 2166136261 };
          sql.exec("INSERT INTO member VALUES (?, ?, ?, 0)", me.id, hash, me.name); room.members.push(me);
        }
      }
      const name = this.unique(room, wish, me.id); if (name !== me.name) { sql.exec("UPDATE member SET name = ? WHERE id = ?", name, me.id); me.name = name; }
    }
    for (const [old, b] of this.live()) if (b.m === me.id) { this.error(old, 10, "CONNECTED FROM ANOTHER PLACE"); old.serializeAttachment({ m: -2 }); this.shut(old, 1008, "another place"); }
    ws.serializeAttachment({ m: me.id, n: me.name, s: "", t: now, l: a.l }); this.visited();
    const here = new Map(this.live().map(x => [x[1].m, x[1]])), w = new Writer(WELCOME, 1024).u8(me.id).u8((me.id === 0 ? 1 : 0) | (room.locked ? 2 : 0)).u8(room.members.length);
    for (const m of room.members) { const h = here.get(m.id); w.u8(m.id).str(m.name).u8(h ? 1 : 0).str(h ? h.s : ""); }
    const logs = room.members.filter(m => m.count); w.u8(logs.length); for (const m of logs) w.u8(m.id).u32(m.count);
    this.put(ws, w.str(a.a).u32(me.chk).done()); this.tell(me.id, me.name, 1, "", ws);
  }
  /** Two with the same name: BOB and BOB 2. */
  unique(room, wish, id) { for (let k = 1; ; k++) { const n = k === 1 ? wish : wish.slice(0, k < 10 ? 14 : 13).trimEnd() + " " + k; if (!room.members.some(m => m.id !== id && m.name === n)) return n; } }

  pass(ws, a, r) {
    const to = r.u8(), data = r.blob(); r.end(); if (data.length > MAX_SEND) return this.error(ws, 6, "SEND TOO BIG");
    const m = new Writer(FROM, data.length + 8).u8(a.m).blob(data).done(); for (const [w, b] of this.live()) if (b.m !== a.m && (to === 255 || to === b.m)) this.put(w, m);
  }

  /** Everything beyond what he has, half a megabyte at a time; the empty message for author 255 at the end says "ask again if something is missing". */
  have(ws, a, r) {
    const n = r.u8(), has = new Array(MAX_MEMBERS).fill(0); for (let i = 0; i < n; i++) { const m = r.u8(), c = r.u32(); if (m >= MAX_MEMBERS) throw new Bad("WRONG MEMBER"); has[m] = c; } r.end();
    let room = this.load(), left = HELPING; if (room) for (const m of room.members) {
      if (has[m.id] >= m.count || left <= 0) continue; let first = has[m.id], list = [], size = 0;
      const flush = () => { if (list.length) this.put(ws, packed(ENTRIES, m.id, first, list)); first += list.length; list = []; size = 0; };
      for (const e of this.sql.exec("SELECT data FROM log WHERE k >= ? AND k < ? ORDER BY k", m.id * SEAT + first, m.id * SEAT + m.count)) { const d = new Uint8Array(e.data); if (size + d.length + 4 > BATCH) flush(); list.push(d); size += d.length + 4; left -= d.length + 4; if (left <= 0) break; }
      flush();
    }
    this.put(ws, packed(ENTRIES, 255, 0, []));
  }

  push(ws, a, r) {
    const first = r.u32(), n = r.u16(), list = []; let big = false; for (let i = 0; i < n; i++) { const e = r.blob(); if (!e.length) throw new Bad("EMPTY ENTRY"); if (e.length > MAX_ENTRY) big = true; list.push(e); } r.end();
    const room = this.load(); if (!room || !room.league) return this.error(ws, 9, "NOTHING IS STORED HERE"); if (big) return this.error(ws, 6, "ENTRY TOO BIG");
    const me = room.members[a.m], known = Math.min(n, me.count - first), base = a.m * SEAT; if (first > me.count) return this.error(ws, 5, "ENTRIES ARE MISSING BEFORE THESE");
    if (known > 0) { let i = 0; for (const e of this.sql.exec("SELECT data FROM log WHERE k >= ? AND k < ? ORDER BY k", base + first, base + first + known)) if (!same(new Uint8Array(e.data), list[i++])) return this.error(ws, 5, "ANOTHER ENTRY IS STORED HERE"); }
    const fresh = list.slice(known);
    if (fresh.length) {
      let size = 0, all = 0; for (const e of fresh) size += e.length; for (const m of room.members) all += m.size;
      if (me.count + fresh.length > MAX_ENTRIES || all + size > MAX_ROOM) return this.error(ws, 8, "THE ROOM IS FULL OF ENTRIES");
      let k = me.count, sum = me.size, chk = me.chk; const from = k;
      this.ctx.storage.transactionSync(() => { for (const e of fresh) { sum += e.length; chk = chain(chk, e); this.sql.exec("INSERT INTO log VALUES (?, ?, ?, ?)", base + k++, sum, chk, e.slice().buffer); } });
      me.count = k; me.size = sum; me.chk = chk; const m = packed(ENTRIES, a.m, from, fresh); for (const [w, b] of this.live()) if (b.m !== a.m) this.put(w, m);
    }
    this.put(ws, new Writer(ACK).u32(me.count).done());                                          // the runtime holds it back until the rows are safely on disk
  }

  admin(ws, a, r) {
    const op = r.u8(), id = r.u8(); r.end(); const room = this.load();
    if (!room || a.m !== 0 || op > 3 || op === 2 && (id === 0 || id >= room.members.length)) return this.error(ws, 9, "NOT ALLOWED");
    if (op < 2) { const v = op === 0; if (room.locked !== v) { this.sql.exec("UPDATE room SET locked = ?", v ? 1 : 0); room.locked = v; } }
    else if (op === 2) { if (!room.members[id].free) { this.sql.exec("UPDATE member SET free = 1 WHERE id = ?", id); room.members[id].free = true; } }
    else { const m = new Writer(CLOSED).done(); for (const [w] of this.live()) { this.put(w, m); w.serializeAttachment({ m: -2 }); this.shut(w, 1000, "deleted"); } return this.wipe(); }
  }
}
