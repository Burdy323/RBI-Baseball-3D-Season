# The relay

The relay is a small program on your own free Cloudflare account. Two players' PCs meet there, and a shared season waits there for whoever is not at his PC at the moment. The game works without it too, but then only inside one house, or while the PC that made the league is on.

You do this once. It takes about ten minutes and costs nothing.

## 1. A free Cloudflare account

1. Open https://dash.cloudflare.com/sign-up and make an account. The free plan is enough, and you need no domain of your own.
2. Click the link in the e-mail they send you.
3. In the dashboard open **Workers & Pages** (on the left, it may be under **Compute**). Your account already has a name there, ending in `workers.dev`; the page shows it as **Your subdomain**. It becomes part of the relay's address and other players can see it. If you do not like it, click **Change** beside it now, before you run the script: later the relay's address would change with it. You would have to run the script again, and everybody would have to enter the new address (MULTIPLAYER, CONNECTION); the seasons that have already begun then follow by themselves.

## 2. A token for the script

The token lets the script put the relay there for you. It needs exactly two rights.

1. In the dashboard click your profile icon, then **Settings**, then **API tokens** (or open https://dash.cloudflare.com/profile/api-tokens), and click **Create token**.
2. Any name will do, for example `RBI relay`. Under **Policies** click **Start from scratch**, not one of the ready-made templates, and then **Start with an Account policy**.
3. Choose your own account, if you are asked for one, and add these two permissions:

   | Permission | Level |
   |---|---|
   | Workers Scripts | Edit (some lists call it Write) |
   | Account Settings | Read |

4. If you like, set an end date of tomorrow: the token is only needed while the script runs.
5. Click **Continue to summary**, then **Create token**, and copy the long line. Cloudflare shows it only this once.

Cloudflare moves these pages around now and then. If yours look different, the two permissions are what matters.

Treat the token like a password: do not send it to anybody, and do not paste it anywhere but into the script.

## 3. Run the script

Open the folder with these files, click into the address line of the window, type `powershell` and press Enter. Then:

    powershell -ExecutionPolicy Bypass -File setup-relay.ps1

Paste the token (you will not see it) and press Enter. At the end the script shows the address, something like `wss://rbi-relay.yourname.workers.dev`, and writes it into `..\data\relay.txt`, where the game looks for it. If you open the same address with `https://` in a browser, it says that it is running.

Now delete the token on the page from step 2. The relay does not need it.

Whenever there is a new `worker.js`, run the script again (with a new token). Rooms and seasons stay.

## Updates for your friends

The relay can also hand out new versions of the game. Once:

1. In the game folder run `powershell -ExecutionPolicy Bypass -File publish.ps1 -KeyOnly`. It makes the key that signs your updates: the secret half stays on this PC (`RBI Baseball publishing key` in your user folder), the public half goes into the program and to the relay.
2. Run `setup-relay.ps1` again, with a new token (step 2 and 3 above). Rooms and seasons stay.
3. Publish (below), then give every friend the new `RBI Season.exe` by hand one last time.

From then on double-click `Publish Update.cmd` in the game folder. It builds the program with the next number and sends only the files that are new. Friends' programs look for updates at the title page. The cartridge file, saves, settings and `relay.txt` are never sent. The free plan is ample: about 25 MB lie on the relay, and a look for updates is 2 requests.

## Who can use it

Everybody whose game knows the address, for his own rooms. Nobody can enter a room without its code. If you want to keep strangers out altogether, start the script with `-Key SOMEWORD`: then only games that know this word can use the relay. The script writes the word behind the address into `data\relay.txt`; give your friends this file, or let them type the address, a blank and the word under MULTIPLAYER, CONNECTION, RELAY ADDRESS.

## Is it big enough?

One finished game of a season takes about 300 bytes, so a full season of one manager takes about 50 KB. The free plan holds 5 GB: that is thousands of leagues.

What counts is traffic in one day. These are the free plan's limits (as of December 2026) and what the game uses of them:

| Free each day | What the game uses |
|---|---|
| 100,000 requests | connecting is 1; 20 messages are 1. A live game of 20 minutes that has to go **through** the relay takes some 7,000 to 8,000. Most live games go straight from PC to PC and take 2 or 3. An open season page or a lobby in which nothing happens takes none |
| 100,000 rows written | 1 for each result, lineup or trade; 5 for a new league |
| 13,000 GB-seconds | only while messages are coming in; a quiet room sleeps, however many are connected. A live game of 20 minutes through the relay takes about 150 |

So hundreds of players can share seasons on it. About 12 live games a day could go through the relay completely. If a limit is reached, the relay pauses until midnight UTC (it costs nothing). Nothing is lost: every PC has its own copy of the season and catches up the next day.

## What is stored

For a room: its code, the names the players typed in, whether the room is closed to new players, and the date of the last visit. For each player a check number (SHA-256) of a random key that his game made up; the key itself is not stored. For a league also its entries: results, lineups, trades. The relay's program stores no addresses, e-mails or messages, and keeps no log. Cloudflare itself sees the players' internet addresses, as every web service does.

An exhibition room is deleted a day after the last player left, a league 400 days after the last visit. One league holds 26 players, 6,000 entries of each and 8 MB at most.

## Delete it

- One league: the game has no button for that. A league goes by itself 400 days after the last visit.
- Everything: in the Cloudflare dashboard open **Workers & Pages**, **rbi-relay**, **Settings**, and at the bottom **Delete**. That deletes all rooms and leagues with it. Each player still has the season on his own PC. Delete `data\relay.txt` as well.
