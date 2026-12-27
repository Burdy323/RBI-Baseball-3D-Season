using System;
using System.Collections.Generic;
using System.Threading;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    // Who opens his mouth, and when. Everything here runs on the sound thread, once every five milliseconds, except Cast.
    sealed partial class CrowdSound
    {
        // ------------------------------------------------------------------ the pieces by what they are good for

        volatile object cast; int[] burst, crowdRoar, calm, close, loud, small, medium, big, roar, whoop, whistle, laugh, shout, kids, angryMan, safeMan, oh, ohBig, gasp, sigh, groan, groanBig, grumble, boo, booBig, angry, handsFew, handsMany, clap; int[][][] seller = new int[0][][]; int[] from = new int[0]; long[] used; float[] pause;       // pause: how many seconds a piece is silent after it has been heard
        int[] Those(CrowdPack p, string names) { List<int> o = new List<int>(); foreach (string s in names.Split(' ')) for (int i = 0; i < p.All.Length; i++) if (p.All[i].Name == s) o.Add(i); return o.ToArray(); }
        /// <summary>On the game thread, as soon as the list of the recordings has been read; the pieces themselves may still be on their way.</summary>
        void Cast()
        {
            CrowdPack p = CrowdPack.Now; if (p == null) return; used = new long[p.All.Length]; pause = new float[used.Length]; for (int i = 0; i < used.Length; i++) { used[i] = -900L * Rate; pause[i] = Pause(p.All[i].Name); } calm = Those(p, "BED_05 BED_01"); close = Those(p, "BED_02 BED_04 BED_03 BED_02 BED_04 BED_01"); loud = Those(p, "BED_06 BED_03");
            small = Those(p, "CHEER_12 CHEER_13 CHEER_14 CHEER_15 CHEER_16 CHEER_17 CHEER_19 CHEER_20 CHEER_21 CHEER_22 CHEER_23 CHEER_24 CHEER_25 CHEER_26 CHEER_27 CHEER_30 WHOOP_02 WHOOP_22 WHOOP_25"); medium = Those(p, "CHEER_06 CHEER_07 CHEER_08 CHEER_09 CHEER_10 CHEER_11 CHEER_12 CHEER_15 CHEER_24 CHEER_28 CHEER_29"); big = Those(p, "CHEER_01 CHEER_02 CHEER_03 CHEER_04 CHEER_05"); roar = Those(p, "ROAR_01 ROAR_02 ROAR_03 ROAR_04"); crowdRoar = Those(p, "ROAR_01 ROAR_02 ROAR_03"); burst = Those(p, "CHEER_01 CHEER_02 CHEER_03 CHEER_07 CHEER_08 CHEER_10");       // burst: those that begin with a bang
            whoop = Those(p, "WHOOP_01 WHOOP_02 WHOOP_03 WHOOP_04 WHOOP_05 WHOOP_06 WHOOP_07 WHOOP_08 WHOOP_09 WHOOP_10 WHOOP_11 WHOOP_12 WHOOP_13 WHOOP_14 WHOOP_15 WHOOP_16 WHOOP_17 WHOOP_18 WHOOP_19 WHOOP_20 WHOOP_21 WHOOP_22 WHOOP_23 WHOOP_24 WHOOP_25 SHOUT_46 SHOUT_47 SHOUT_50"); whistle = Those(p, "WHISTLE_01 WHISTLE_02 WHISTLE_03 WHISTLE_04 WHISTLE_05 WHISTLE_06 WHISTLE_07 WHISTLE_08 WHISTLE_09 WHISTLE_10"); laugh = Those(p, "LAUGH_01 LAUGH_02 LAUGH_03 LAUGH_04 LAUGH_05 LAUGH_06 LAUGH_07");
            shout = Those(p, "SHOUT_02 SHOUT_03 SHOUT_04 SHOUT_07 SHOUT_08 SHOUT_09 SHOUT_10 SHOUT_12 SHOUT_13 SHOUT_14 SHOUT_15 SHOUT_16 SHOUT_17 SHOUT_18 SHOUT_19 SHOUT_11 SHOUT_27 SHOUT_38 SHOUT_39 SHOUT_40 SHOUT_42 SHOUT_43 SHOUT_44 SHOUT_45 SHOUT_48 SHOUT_49 SHOUT_51"); kids = Those(p, "SHOUT_20 SHOUT_21 SHOUT_25 SHOUT_26 SHOUT_30 SHOUT_31 SHOUT_32 SHOUT_33 SHOUT_34 SHOUT_35 SHOUT_36 SHOUT_37 CHEER_17 CHEER_18"); safeMan = Those(p, "SHOUT_01"); angryMan = Those(p, "SHOUT_03 SHOUT_04 SHOUT_06 SHOUT_22 SHOUT_23 SHOUT_24 SHOUT_07 SHOUT_38 SHOUT_41 SHOUT_42 SHOUT_45 SHOUT_28");
            oh = Those(p, "OOH_05 OOH_06 OOH_07 GASP_04 GASP_06 GASP_07 CHEER_30 SHOUT_37"); ohBig = Those(p, "OOH_01 OOH_03 OOH_04 OOH_02"); gasp = Those(p, "GASP_05 GASP_06 GASP_07 GASP_08 GASP_09"); sigh = Those(p, "GROAN_06 GASP_03 GASP_01 SHOUT_05 GASP_02 GRUMBLE_05 SHOUT_42"); groan = Those(p, "GROAN_05 GROAN_07 GROAN_08 GROAN_09 GROAN_10 GROAN_11 GROAN_12"); groanBig = Those(p, "GROAN_01 GROAN_02 GROAN_03 GROAN_04 GROAN_08 GROAN_10 GROAN_11"); grumble = Those(p, "GRUMBLE_01 GRUMBLE_02 GRUMBLE_03 GRUMBLE_04 ANGRY_04");
            boo = Those(p, "BOO_01 BOO_02 BOO_03 BOO_06 BOO_08"); booBig = Those(p, "BOO_04 BOO_01 BOO_02 BOO_05 BOO_07 BOO_09"); angry = Those(p, "ANGRY_01 ANGRY_02 ANGRY_03 ANGRY_04 ANGRY_05 ANGRY_06"); handsFew = Those(p, "APPLAUSE_04 APPLAUSE_03 APPLAUSE_05 APPLAUSE_07 APPLAUSE_08 APPLAUSE_09"); handsMany = Those(p, "APPLAUSE_01 APPLAUSE_02 APPLAUSE_03 APPLAUSE_06 APPLAUSE_10"); clap = Those(p, "CLAP_01 CLAP_02");
            // The hawkers, V<man>_<call>_<A, B or C><where it comes from in degrees, + left, - right>: seller[man][call] has the same call from a few rows away, from a section away and from across the park.
            List<int[][]> all = new List<int[][]>(); from = new int[used.Length]; for (int h = 1; h < 20; h++) { List<int[]> calls = new List<int[]>(); string last = ""; for (int i = 0; i < p.All.Length; i++) { string n = p.All[i].Name; if (!n.StartsWith("V" + h + "_") || n.Length < 8 || n.IndexOf('_', 3) < 0) continue; int k = n.IndexOf('_', 3); string word = n.Substring(0, k + 1); if (n[k + 1] != 'A' || word == last) continue; last = word; int[] f = { i, -1, -1 }; for (int j = 0; j < p.All.Length; j++) if (p.All[j].Name.StartsWith(word)) { int d = p.All[j].Name[k + 1] - 'A'; if (d >= 0 && d < 3) { f[d] = j; int.TryParse(p.All[j].Name.Substring(k + 2), System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out from[j]); } } if (f[1] >= 0 && f[2] >= 0) calls.Add(f); } if (calls.Count > 0) all.Add(calls.ToArray()); } seller = all.ToArray();
            pack = p; Thread.MemoryBarrier(); cast = p;
        }
        /// <summary>How long nobody hears the same again: words longest, one voice long, many voices together less.</summary>
        static float Pause(string n) { if (n == "SHOUT_01" || n == "OOH_08" || n == "SHOUT_11" || n == "SHOUT_16" || n == "SHOUT_27" || n == "SHOUT_28" || n == "SHOUT_29" || n == "SHOUT_38") return 900; if (n.StartsWith("SHOUT")) return 420; if (n.StartsWith("WH") || n.StartsWith("LAUGH")) return 260; if (n.StartsWith("ROAR") || n.StartsWith("BOO") || n.StartsWith("ANGRY") || n.StartsWith("GRUMBLE")) return 110; if (n.StartsWith("GASP") || n == "GROAN_06") return 160; if (n.StartsWith("APPL")) return 45; return 75; }
        /// <summary>One of these that has rested long enough, rather one that has not been heard for long. -1: all of them have been heard a short while ago; somebody else will have to do.</summary>
        int May(int[] from) { int best = -1; float top = -1; for (int i = 0; i < from.Length; i++) { int k = from[i]; if (k >= pack.Done || pack.All[k].Len == 0) continue; float s = (clock - used[k]) / (float)Rate; if (s < pause[k]) continue; s = Math.Min(900, s) * (.35f + Rnd()); if (s > top) { top = s; best = k; } } if (best >= 0) { rested = 999; used[best] = clock; } return best; }
        /// <summary>The same where somebody must be heard: if all have been heard just now, the one that rested longest, another part of it. -1: none is there yet.</summary>
        int Pick(int[] from) { int best = May(from); float top = -1; if (best >= 0) return best; for (int i = 0; i < from.Length; i++) { int k = from[i]; if (k >= pack.Done || pack.All[k].Len == 0) continue; float s = ((clock - used[k]) / (float)Rate + 1) / pause[k]; if (s > top) { top = s; best = k; } } if (best >= 0) { rested = (clock - used[best]) / (float)Rate; used[best] = clock; } return best; }
        float rested = 999;       // how long the piece that Pick gave last had been silent
        float On(int piece) { return piece < 0 ? 0 : pack.All[piece].On / (float)pack.All[piece].Rate; }

        // ------------------------------------------------------------------ building blocks

        /// <summary>A group of people starts together: the piece begins shortly before its own attack, so that it is heard after hit seconds.</summary>
        int Group(int piece, float db, float pan, float width, float hit, float most) { if (piece < 0) return -1; float lead = R(.06f, .14f), skip = Math.Max(0, On(piece) - lead), rise = .04f; float long1 = pack.All[piece].Len / (float)pack.All[piece].Rate - skip; if (rested < 70 && long1 > 3) { skip += R(.15f, .45f) * long1; rise = .12f; if (most > 0) most = Math.Min(most, long1 * .5f); } rested = 999;       // heard a moment ago: another part of it
            return Play(piece, Crowd, db, pan, width, 0, hit - lead, R(.955f, 1.045f) * lift, skip, most, rise, most > 0 ? Math.Min(4, most * .5f) : .3f); }
        /// <summary>One man, or a few who sit together. far 0 beside you .. 1 at the other end of the park.</summary>
        int Single(int piece, float db, float pan, float far, float hit) { if (piece < 0) return -1; float skip = Math.Max(0, On(piece) - .15f); return Play(piece, One, db, pan, 0, far, hit, R(.91f, 1.09f) * lift, skip, 0, .02f, .1f); }
        float lift = 1;       // in a rally the voices get a little higher
        float Side() { float p = R(.25f, .95f); return Luck(.5f) ? p : -p; }

        /// <summary>The home club's people cheer: .1 a few of them, .4 a good part of the park, .7 all, 1 the roof flies off. hit: seconds until it breaks out.</summary>
        void Cheer(float much, float hit)
        {
            much = Clamp(much); float db = Over(-14.3f + 15.5f * much, much), p = Side(), full = (people - 26) / 30; much += .06f * full;
            if (much < .24f)
            {
                // Not the park: two or three of them, each for himself.
                bool one = Luck(.55f); if (one) Single(May(Luck(.6f) ? whoop : shout), db + 6, p, R(0, .45f), hit); else Group(May(small), db + 3, p, .15f, hit, R(1.4f, 2.6f)); if (Luck(.35f)) Single(May(whoop), db + 5, -p * R(.4f, 1), R(.15f, .6f), hit + R(.1f, .8f)); if (Luck(.22f)) Single(May(whistle), db + 5, R(-.9f, .9f), R(.1f, .7f), hit + R(.2f, 1.2f)); if (Luck(.45f)) Few(db + 3, -p, hit + R(.1f, .5f));
            }
            else if (much < .50f)
            {
                Group(Pick(medium), db, p * .4f, .7f, hit, R(3.5f, 6.5f)); Group(Pick(small), db - 1, -p, .3f, hit + R(.05f, .45f), 0); if (Luck(.7f)) Group(Pick(handsFew), db - 2, p * .7f, .6f, hit + R(.4f, 1), R(3, 6)); if (Luck(.5f)) Single(May(whistle), db + 3, R(-.9f, .9f), R(0, .6f), hit + R(.4f, 1.8f)); if (Luck(.7f)) Single(May(whoop), db + 3, -p * R(.3f, 1), R(0, .5f), hit + R(.1f, 1.2f));
            }
            else if (much < .80f)
            {
                Group(Pick(Luck(.6f) ? burst : big), db, 0, .85f, hit, R(6, 9.5f)); Group(Pick(medium), db - 1, p * .8f, .45f, hit + R(0, .25f), R(4, 8)); if (Luck(.75f)) Group(Pick(medium), db - 2, -p * .8f, .45f, hit + R(.2f, .9f), R(4, 7)); if (Luck(.8f)) Group(Pick(handsMany), db - 3, 0, .8f, hit + R(1, 2), R(4, 7)); Cries(1 + (int)R(0, 2.99f), db, hit + .2f, 3.5f);
            }
            else
            {
                db -= 1.5f; Group(Pick(burst), db + 2, p * .5f, .7f, hit, R(8, 11)); Group(Pick(crowdRoar), db + 1, 0, .9f, hit + R(0, .12f), much > .97f ? R(17, 22) : R(12, 16)); if (much <= .97f) { Group(Pick(medium), db - 4, p * .5f, .6f, hit + R(6.5f, 8), R(5, 7)); Group(Pick(handsFew), db - 5, -p, .4f, hit + R(8, 9.5f), R(4, 6)); }       // the first voice carries the attack; the last ones cheer while he comes home
                Group(Pick(big), db - 1, -p * .6f, .6f, hit + R(.15f, .5f), R(8, 11)); Group(Pick(medium), db - 1, p, .3f, hit + R(.05f, .3f), 0); Group(Pick(medium), db - 2, -p, .3f, hit + R(1.5f, 3.5f), 0); Group(Pick(handsMany), db - 3, 0, .8f, hit + R(3.5f, 5), 0); Cries(5 + (int)R(0, 3.99f), db, hit + .3f, 8);
                if (much > .97f) { Group(Pick(crowdRoar), db, 0, .9f, hit + R(5, 7), R(16, 20)); Group(Pick(big), db - 1, -p * .4f, .7f, hit + R(9, 11), 0); Group(Pick(handsMany), db - 2, 0, .8f, hit + R(12, 14), 0); Cries(6, db - 1, hit + 8, 10); }
            }
        }
        /// <summary>A few hands somewhere, soon over.</summary>
        void Few(float db, float pan, float hit) { int k = Pick(handsFew); if (k < 0) return; float sec = pack.All[k].Len / (float)pack.All[k].Rate; Play(k, One, db - 2, pan, .12f, R(0, .6f), hit, R(.93f, 1.08f), R(.05f, .6f) * sec, R(.9f, 2.2f), .05f, .7f); rested = 999; }
        /// <summary>When people are shouting already, the next great thing must still be heard: a little over what there is.</summary>
        float Over(float db, float much) { if (much < .35f) return db; float now = 10 * (float)Math.Log10(loudNow + 1e-6f); return Math.Max(db, Math.Min(now + 1, 1)); }
        /// <summary>Whoops and whistles that stand out of the noise.</summary>
        void Cries(int n, float db, float from, float within) { for (int i = 0; i < n; i++) Single(May(Luck(.36f) ? whistle : Luck(.8f) ? whoop : kids), db + R(-1, 2), R(-.95f, .95f), R(0, .45f), from + within * (i + Rnd()) / n); }

        /// <summary>Disappointment: .1 somebody sighs, .5 a long aww, 1 the whole park.</summary>
        void Groan(float much, float hit)
        {
            much = Clamp(much); float db = Over(-13 + 15 * much, much), p = Side(); if (much < .22f) { int k = Luck(.6f) ? May(sigh) : -1; if (k >= 0) Group(k, db + 3, p, .15f, hit, 0); else Single(May(angryMan), db + 5, -p, R(0, .5f), hit); if (Luck(.3f)) Single(May(angryMan), db + 4, -p, R(.2f, .7f), hit + R(.5f, 1.6f)); }
            else if (much < .50f) { Group(Pick(groan), db, p * .3f, .7f, hit, 0); Group(Pick(sigh), db - 2, -p, .3f, hit + R(.05f, .35f), 0); if (Luck(.5f)) Single(May(angryMan), db + 3, R(-.9f, .9f), R(.1f, .6f), hit + R(.9f, 2.4f)); if (Luck(.5f)) Group(May(grumble), db - 3, p, .5f, hit + R(1, 2), R(3, 5)); }
            else { Group(Pick(groanBig), db, 0, .8f, hit, 0); Group(Pick(groan), db - 1, p * .8f, .4f, hit + R(.05f, .3f), 0); Group(Pick(sigh), db - 1, -p, .2f, hit + R(.1f, .4f), 0); Group(Pick(grumble), db - 5, -p * .4f, .6f, hit + R(2, 3), R(4, 7)); Single(Pick(angryMan), db, R(-.9f, .9f), R(.1f, .5f), hit + R(1.4f, 3)); }
        }
        void Boo(float much, float hit) { float db = -11 + 12 * Clamp(much), p = Side(); if (much < .45f) { Group(Pick(boo), db, p, .35f, hit, R(2.5f, 5)); if (Luck(.5f)) Single(Pick(angryMan), db + 1, -p, R(.1f, .6f), hit + R(.4f, 2)); } else { Group(Pick(booBig), db, 0, .8f, hit, R(5, 9)); Group(Pick(boo), db - 1, p, .4f, hit + R(.2f, .8f), R(4, 7)); for (int i = 0; i < 2; i++) Single(Pick(angryMan), db, R(-.9f, .9f), R(.1f, .6f), hit + R(.6f, 4)); } }
        void Anger(float much, float hit) { float db = -11 + 12 * Clamp(much), p = Side(); Group(Pick(angry), db, p * .5f, .6f, hit, R(3, 6.5f)); if (Luck(.7f)) Single(Pick(angryMan), db + 1, -p, R(0, .5f), hit + R(.2f, 1.2f)); if (much > .5f) Group(Pick(boo), db - 2, -p * .6f, .5f, hit + R(.5f, 1.2f), R(4, 6)); }
        long clapped = -1L << 40;
        void Applause(float much, float hit)
        {
            if (clock - clapped < 3L * Rate) much = Math.Min(much, .3f); clapped = clock; float db = -13 + 14 * Clamp(much), p = Side(); if (much < .25f) { Few(db + 4, p, hit); if (Luck(.5f)) Few(db + 2, -p, hit + R(.2f, .9f)); } else if (much < .35f) Group(Pick(handsFew), db + 1, p, .4f, hit, R(2, 4)); else { Group(Pick(handsMany), db, 0, .8f, hit, R(4, 8)); if (Luck(.6f)) Group(Pick(handsFew), db - 1, p, .3f, hit + R(.2f, .8f), R(3, 5)); }       // two applauses at once would only be a hiss
        }
        void Ooh(float much, float hit) { float db = -11 + 12 * Clamp(much), p = Side(); if (much < .3f) Group(Pick(oh), db, p, .35f, hit, 0); else { Group(Pick(ohBig), db, 0, .8f, hit, R(3, 5)); if (Luck(.6f)) Group(Pick(oh), db - 1, p, .3f, hit + R(0, .2f), 0); } }
        /// <summary>The visitors have brought some friends; they sit together, far away.</summary>
        void Guests(float much, float hit) { float db = -11 + 11 * Clamp(much); Play(Pick(small), Crowd, db, .62f, .1f, .5f, hit, R(.96f, 1.04f), 0, 0, .05f, .3f); if (much > .5f) Play(Pick(medium), Crowd, db - 1, .5f, .15f, .5f, hit + R(.1f, .3f), R(.96f, 1.04f), 0, R(4, 6), .05f, 2); if (Luck(.5f)) Single(Pick(whistle), db, .7f, .6f, hit + R(.5f, 2)); }
        void Laugh(float db, float hit) { float p = Side(); Group(May(laugh), db, p, .2f, hit, 0); if (Luck(.4f)) Group(May(laugh), db - 3, -p, .2f, hit + R(.2f, .7f), 0); }
        /// <summary>What was shouted before is over: the park has something else to say.</summary>
        void Turn(float seconds) { Drop(Crowd, seconds); Drop(Flight, seconds * .6f); }

        // ------------------------------------------------------------------ the park makes something of what happens

        void React(Fan what, float much)
        {
            float t = R(.16f, .34f); lastWord = clock; switch (what)
            {
                case Fan.PlayBall: Cheer(.42f, .3f); Applause(.5f, .5f); break;
                case Fan.StrikeGood: if (much < .24f && Luck(.42f)) break; if (Luck(.7f)) Cheer(much, t); else Applause(much + .05f, t); break;       // by no means every pitch gets an answer
                case Fan.TwoStrikes: if (Luck(.45f)) Single(May(Luck(.6f) ? whistle : kids), -2, Side(), R(0, .5f), R(.5f, 1)); break;
                case Fan.StrikeBad: if (much < .2f && Luck(.5f)) break; if (Luck(.3f)) Single(May(angryMan), -5 + 8 * much, Side(), R(.1f, .6f), t + .2f); else Groan(much, t); break;
                case Fan.Strikeout: Cheer(much, t); Applause(much * .9f, t + .5f); break;
                case Fan.OurStrikeout: Groan(much, t); if (much > .45f && Luck(.35f)) Boo(.3f, t + 1.2f); if (Luck(.4f)) Guests(.2f, t + .2f); break;
                case Fan.BallGood: if (much > .2f) { Applause(much, t); if (Luck(.5f)) Cheer(.12f, t); } else if (Luck(.35f)) Single(May(Luck(.5f) ? shout : whoop), -5, Side(), R(.1f, .6f), t); break;
                case Fan.BallBad: if (much < .2f && Luck(.6f)) break; if (Luck(.5f)) Groan(much, t); else Single(May(angryMan), -4 + 6 * much, Side(), R(.1f, .7f), t + .1f); break;
                case Fan.Walk: Cheer(much, t); Applause(much, t + .3f); break;
                case Fan.WalkBad: Groan(much, t); if (Luck(.35f)) Boo(.25f, t + 1); break;
                case Fan.HitByPitch: Ooh(.6f, .14f); Anger(much, .8f); Boo(.6f, 1.6f); break;
                case Fan.TheyAreHit: Ooh(.35f, .14f); break;
                case Fan.Crack: if (much > .2f) { if (Luck(.28f)) Group(May(oh), -6, Side(), .3f, R(.12f, .22f), R(.9f, 1.4f)); if (Luck(.5f)) Single(May(Luck(.6f) ? shout : whoop), -2, Side(), R(0, .5f), R(.15f, .5f)); } else if (Luck(.3f)) Single(May(shout), -4, Side(), R(.1f, .6f), R(.2f, .6f)); break;
                case Fan.FoulHope: Drop(Flight, .3f); Groan(.12f + .3f * much, t); break;
                case Fan.Foul: Drop(Flight, .4f); if (Luck(.35f)) Ooh(.2f, t); else if (Luck(.25f)) Laugh(-5, R(.7f, 1.4f)); break;
                case Fan.Single: Drop(Flight, .3f); Cheer(much, .14f); break;
                case Fan.MoreBases: Cheer(much, .15f); Cries(2, -1, .1f, 1.5f); break;
                case Fan.HitAgainst: Drop(Flight, .3f); Groan(much, t); Guests(.35f, t); break;
                case Fan.Homer: Drop(Flight, .35f); Cheer(Math.Max(.85f, Math.Min(.96f, much)), .15f); break;
                case Fan.WalkOff: Drop(Flight, .35f); Drop(Hands, .2f); Cheer(1, .15f); break;
                case Fan.HomerAgainst: Turn(.25f); Group(Pick(gasp), 0, 0, .8f, .14f, 0); Group(Pick(groanBig), -1 + 2 * much, 0, .8f, R(.6f, .8f), 2.3f); Group(Pick(sigh), -2, Side(), .2f, R(.9f, 1.2f), 1.6f); Guests(.95f, .5f); Single(Pick(angryMan), -1, Side(), R(.1f, .5f), R(3.8f, 5.2f)); Group(Pick(grumble), -5, 0, .7f, R(5, 6), R(4, 7)); if (Luck(.65f)) Boo(.3f + .3f * much, R(5.4f, 7)); hold = clock + 4 * Rate; break;       // a gasp, a groan, and then only the visitors' friends are heard for a moment
                case Fan.Caught: Drop(Flight, .3f); Cheer(much, t); Applause(much, t + .3f); break;
                case Fan.GreatCatch: Drop(Flight, .3f); Ooh(.5f, .14f); Cheer(much, .5f); Applause(much + .15f, .8f); break;
                case Fan.OurFlyOut: Drop(Flight, .30f); Groan(much, .15f); if (much > .5f && Luck(.6f)) Applause(.25f, 2.2f); break;
                case Fan.Robbed: Drop(Flight, .30f); Ooh(.6f, .14f); Groan(Math.Max(.5f, much), .55f); Applause(.3f, 2); break;
                case Fan.GroundOut: Cheer(much * .8f, t); Applause(much, t + .2f); break;
                case Fan.OurGroundOut: Groan(much, t); break;
                case Fan.OutAtBase: Groan(much, t); Anger(.35f + .4f * much, t + .5f); if (Luck(.5f)) Single(Pick(safeMan), -2, Side(), R(0, .3f), t + R(1.2f, 2.2f)); break;
                case Fan.DoublePlay: Ooh(.25f, .12f); Cheer(much, .22f); Applause(much, .8f); break;
                case Fan.OurDoublePlay: Groan(much, .15f); if (Luck(.4f)) Boo(.3f, 1.6f); break;
                case Fan.Safe: Cheer(much, .15f); Cries(1, 0, .1f, .5f); break;
                case Fan.SafeAgainst: if (much < .3f) { if (Luck(.4f)) Single(May(angryMan), -3, Side(), R(.1f, .5f), t); } else if (Luck(.4f)) Anger(much, t); else Groan(much, t); break;
                case Fan.Steal: Cheer(much, .15f); Applause(.35f, .8f); break;
                case Fan.StealAgainst: Groan(much, t); if (Luck(.4f)) Single(Pick(angryMan), -4, Side(), .3f, t + .5f); break;
                case Fan.CaughtStealing: Cheer(much, .15f); Applause(.4f, .6f); break;
                case Fan.OurCaughtStealing: Groan(much, .15f); if (Luck(.6f)) Single(Pick(safeMan), -2, Side(), R(0, .3f), R(1.2f, 2)); break;
                case Fan.OurError: Groan(much, .15f); if (Luck(.75f)) Boo(.25f + .4f * much, 1.1f); break;
                case Fan.TheirError: Cheer(much, .16f); if (Luck(.7f)) Laugh(-3, .8f); break;
                case Fan.Run: Drop(Crowd, 1.5f); Cheer(much, .14f); Cries(2, 1, .1f, 1.2f); Applause(much, 1); break;
                case Fan.Lead: Drop(Crowd, 1.5f); Cheer(Math.Max(.62f, Math.Min(.84f, much)), .14f); Cries(3, 1, .1f, 2); Applause(.7f, 1.2f); break;
                case Fan.RunAgainst: Groan(much, t); Guests(.55f, t); if (much > .45f && Luck(.45f)) Boo(much, 1.5f); break;
                case Fan.LeadAgainst: Groan(much, t); Guests(.8f, t); Boo(.3f + .3f * much, 1.8f); break;
                case Fan.Relief: Applause(.45f, .5f); if (Luck(.5f)) Cheer(.18f, 1); break;
                case Fan.ReliefBooed: Boo(.4f, .4f); if (Luck(.4f)) Applause(.2f, 2.5f); break;
                case Fan.TheirRelief: Cheer(.3f, .4f); if (Luck(.5f)) Laugh(-5, 1.6f); break;
                case Fan.SideRetired: Applause(much + .2f, R(.9f, 1.4f)); if (much > .5f) Cries(2, -2, 1, 3); break;
                case Fan.Rally: Cheer(.38f + .25f * much, .3f); Cries(3, -1, .5f, 2.5f); break;
                case Fan.Seventh: Applause(.55f, .3f); Cheer(.3f, .8f); break;
                case Fan.Win: Drop(Flight, .3f); Cheer(Math.Max(.9f, much), .15f); if (much > .9f) Group(Pick(roar), 0, 0, .9f, 7, 0); Applause(.9f, 4); break;
                case Fan.Loss: Drop(Flight, .3f); Groan(much, t); Applause(.32f, 1.6f); if (much > .5f) Boo(.35f, 2.5f); Guests(.9f, .5f); break;
            }
        }
        long lastWord = -1L << 40, hold;

        // ------------------------------------------------------------------ the direction, every five milliseconds

        readonly float[] feel = new float[Air.Count];
        void Direct()
        {
            for (int i = 0; i < Air.Count; i++) { float to = want[i]; feel[i] += (to - feel[i]) * (i == Air.Rise ? .10f : i == Air.Duck ? .25f : i == Air.Beat ? .5f : .06f); }
            while (listened != said) { Word w = words[listened & 63]; listened++; if (beats - w.Beat < 40) React(w.What, w.Much); }       // what is older was never heard: the sound had stopped
            double loudness = 10 * Math.Log10(crowdNow + 1e-9); float says = Clamp(Speaker); speaking += (says - speaking) * (says > speaking ? .03f : .008f);
            float talk = feel[Air.Talk], heat = feel[Air.Heat], joy = feel[Air.Joy], sorrow = feel[Air.Sorrow], hush = feel[Air.Hush], thin = feel[Air.Thin]; lift += (1 + .045f * heat * heat - lift) * .002f;
            bool sells = clock < soldTo; selling += ((sells ? 1 : 0) - selling) * .012f; gainTo[Bed] = Db(-10.6f + 10.8f * talk + 1.5f * joy - 2.5f * sorrow - 11 * hush - 5 * thin - 2.5f * feel[Air.Duck] - 1.2f * selling); glide[Bed] = hush > .5f ? .02f : .008f; gainTo[Hot] = (float)Math.Sqrt(Clamp(1.15f * heat + .75f * joy - .10f)) * Db(-1.5f - 14 * hush - 6 * thin + 5 * (heat - .6f)); glide[Hot] = .006f; gainTo[Crowd] = Db(-2.5f * thin); gainTo[One] = Db(-1.5f * feel[Air.Duck] - 9 * hush + 2 * heat - 1.5f * talk + 2 - 1.2f * selling); gainTo[Sell] = Db(usual - FileLevel - Calm + Math.Max(-3, Math.Min(4, .6 * (loudness - 1.5 - usual)))); if (glide[Sell] == 0) gain[Sell] = gainTo[Sell]; glide[Sell] = .02f;       // the louder the park, the louder they call, but not by as much
            for (int i = Crowd; i < Groups; i++) if (glide[i] == 0) { glide[i] = .05f; gain[i] = gainTo[i]; } Beds(heat); Flying(); Clapping(); Life(talk, heat, joy, sorrow, hush, thin); Hawkers(hush);
        }
        float speaking;       // 1: the announcer speaks
        float selling; long soldTo;       // while a hawker calls, those beside you talk a little lower
        /// <summary>After a silence everything begins anew.</summary>
        void Again() { for (int i = 0; i < Places; i++) { bedVoice[i] = -1; bedNext[i] = 0; } nextOne = clock + (long)(R(.4f, 1.5f) * Rate); if (nextSeller < clock + 8 * Rate) nextSeller = clock + (long)(R(9, 40) * Rate); calls = 0; soldTo = 0; flying = false; clapVoice = -1; lastWord = clock - 9 * Rate; hold = 0; Array.Copy(want, feel, feel.Length); for (int i = 0; i < Groups; i++) glide[i] = 0; gain[Bed] = .5f; gain[Hot] = 0; loudNow = 0; }

        // ------------------------------------------------------------------ the beds

        // Left, right, all round and behind; the last two are the people who are excited, heard only when there is a reason.
        const int Places = 5; readonly int[] bedVoice = { -1, -1, -1, -1, -1 }; readonly long[] bedNext = new long[Places]; readonly float[] bedDb = new float[Places]; readonly int[] bedWhat = new int[Places]; readonly float[] near = new float[Places], nearTo = new float[Places]; readonly long[] nearNext = new long[Places]; static readonly float[] BedPan = { -.62f, .62f, 0, -.45f, .45f }, BedWide = { .10f, .10f, 1, .55f, .55f }, BedDb = { -2.2f, -2.2f, -5.5f, -2.5f, -2.5f };
        void Beds(float heat)
        {
            for (int b = 0; b < Places; b++)
            {
                // Those who sit there turn away, laugh, come closer: now one side is livelier, now the other, and sometimes both are still.
                if (clock >= nearNext[b]) { nearNext[b] = clock + (long)(R(2.2f, 7) * Rate); nearTo[b] = b == 2 ? R(-3, 1) : Luck(.3f) ? R(1, 3) : R(-6.5f, 0); } near[b] += (nearTo[b] - near[b]) * .004f; if (bedVoice[b] >= 0 && who[bedVoice[b]].On) who[bedVoice[b]].Vol = Db(bedDb[b] + near[b]);
                if (clock < bedNext[b]) continue; bool first = bedVoice[b] < 0, hot = b >= 3; float cross = first ? .08f : R(3.5f, 8), stay = R(12, 27); int[] from = hot ? loud : b == 2 ? calm : close; int k = -1; for (int n = 0; n < 12; n++) { k = from[(int)(Rnd() * from.Length) % from.Length]; if (k >= pack.Done || pack.All[k].Len == 0) { k = -1; continue; } bool twin = false; for (int o = 0; o < Places; o++) if (o != b && bedVoice[o] >= 0 && bedWhat[o] == k) twin = true; if (!twin && (k != bedWhat[b] || Luck(.4f))) break; } if (k < 0) { bedNext[b] = clock + Rate / 4; continue; }
                CrowdPack.Piece q = pack.All[k]; float sec = q.Len / (float)q.Rate, at = R(0, sec), pan = BedPan[b] + R(-.16f, .16f); for (int o = 0; o < Places; o++) if (o != b && bedVoice[o] >= 0 && bedWhat[o] == k) at = (float)(who[bedVoice[o]].Pos / q.Rate + sec * R(.3f, .7f)) % sec;       // the same recording at two places: half of it apart
                bedDb[b] = BedDb[b] + R(-1.2f, 1.2f); int v = Play(k, hot ? Hot : Bed, bedDb[b] + near[b], pan, BedWide[b], 0, 0, R(.955f, 1.04f) * lift, 0, 0, cross, cross); if (v < 0) { bedNext[b] = clock + Rate; continue; } who[v].Pos = at * q.Rate; who[v].Loop = true; who[v].Stop = (long)((stay + cross + 40) * Rate); who[v].Send = hot ? .12f : b == 2 ? .04f : 0; if (!first && who[bedVoice[b]].On) Send(bedVoice[b], cross); bedVoice[b] = v; bedWhat[b] = k; bedNext[b] = clock + (long)(stay * Rate);
            }
        }

        // ------------------------------------------------------------------ a ball flies

        bool flying; int climbs;
        /// <summary>The long rising oh: it begins when people see that the ball carries, grows with its flight, and React cuts it off with what becomes of it.</summary>
        void Flying()
        {
            float r = feel[Air.Rise]; gainTo[Flight] = Db(-11 + 12 * r); glide[Flight] = .06f; if (!flying && r > .13f)
            {
                flying = true; climbs += climbs == 0 ? 1 + (int)(5 * Rnd()) : 1; int a = ohBig.Length > 3 ? ohBig[3] : -1, c = big.Length > 3 ? big[3] : -1, d = roar.Length > 3 ? roar[3] : -1, e = roar.Length > 1 ? roar[1] : -1; int way = climbs % 5, z = way == 4 ? 1 : 0; float up = R(.95f, 1.06f); if (feel[Air.Bat] < .5f) { Lift(way == 0 ? a : way == 3 ? May(loud) : ohBig.Length > 2 ? ohBig[way == 4 ? 0 : way] : -1, 2, 0, way == 0 ? 1.2f : .1f, up * .90f); if (Luck(.5f)) Single(May(angryMan), -3, Side(), R(.1f, .5f), R(.4f, 1.2f)); }       // the visitors' ball: they hold their breath rather than shout
                else if (way == 0) { Lift(a, 4, 0, 1.6f, up); Lift(c, -1, .5f, .9f, up); } else if (way == 1) { Lift(d, 2, 0, 1.7f, up * .92f); Lift(a, 2, -.3f, 2.6f, up); } else if (way == 2) { Lift(e, 0, 0, .5f, up); Lift(ohBig.Length > 2 ? ohBig[2] : -1, -2, -.4f, .1f, up); } else { Lift(z == 1 ? roar.Length > 2 ? roar[2] : -1 : big.Length > 2 ? big[2] : -1, z == 1 ? -1 : 2, .2f, R(1, 2), up); Lift(ohBig.Length > 2 ? ohBig[z] : -1, -3, -.4f, .1f, up); }
                Group(May(oh), -5, Side(), .3f, .1f, 0); if (Luck(.6f)) Single(May(shout), -2, Side(), R(0, .4f), R(.2f, .7f));
            }
            if (flying && r < .05f) { flying = false; Drop(Flight, .5f); }
        }
        void Lift(int piece, float db, float pan, float skip, float speed) { if (piece >= 0 && piece < pack.Done) used[piece] = clock; if (piece >= 0 && piece < pack.Done) Play(piece, Flight, db, pan, .8f, 0, 0, speed, skip, 0, .25f, .5f); }

        // ------------------------------------------------------------------ clapping in time

        int clapVoice = -1, clapKind; long clapFrom; double clapBeat;
        void Clapping()
        {
            bool on = feel[Air.Beat] > .5f; gainTo[Hands] = 1; glide[Hands] = .05f; if (!on) { if (clapVoice >= 0) { Drop(Hands, .13f); clapVoice = -1; } return; }
            if (clapVoice >= 0) { if (who[clapVoice].On && who[clapVoice].Group == Hands) { Lock(); return; } clapVoice = -1; }
            if (clap.Length < 2 || clap[1] >= pack.Done) return; clapKind = Luck(.55f) ? 0 : 1; CrowdPack.Piece q = pack.All[clap[clapKind]]; if (q.Len == 0) return;
            // The tempo of the music, if there is one and the hands can follow it; else about two claps a second.
            double beat = beatSure ? beatLong : R(.47f, .54f) * Rate; while (beat < .40 * Rate) beat *= 2; while (beat > .66 * Rate) beat /= 2; clapBeat = beat; double speed = .5 * Rate / beat; speed = Math.Max(.80, Math.Min(1.27, speed)); double centre = .10 / speed * Rate, first = clock + .10 * Rate + centre; if (beatSure) { double k = Math.Ceiling((first - beatAt) / beat); first = beatAt + k * beat; }
            float skip = Luck(.5f) ? 0 : 1; clapFrom = (long)(first - centre); clapVoice = Play(clap[clapKind], Hands, -1 + 5 * Math.Max(feel[Air.Heat], .2f), 0, 0, 0, (float)((clapFrom - clock) / (double)Rate), (float)speed, skip * (clapKind == 0 ? .5f : 0), 0, .01f, .1f); if (clapVoice < 0) return; who[clapVoice].Loop = true; who[clapVoice].Stop = 60L * Rate; who[clapVoice].Send = .2f;
            if (Luck(.5f)) Single(Pick(whistle), -3, Side(), R(0, .5f), R(.8f, 2.2f));
        }
        /// <summary>The hands stay with the music: a hair quicker or slower until the claps lie on its beats.</summary>
        void Lock()
        {
            int i = clapVoice; if (!beatSure || who[i].Wait > 0) return; CrowdPack.Piece q = pack.All[who[i].Piece]; double at = who[i].Pos / q.Rate - .10, step = .5, off = at / step - Math.Round(at / step - .0), want = (clock - beatAt) / clapBeat; want -= Math.Round(want); double miss = want - off; miss -= Math.Round(miss); double speed = Math.Max(.80, Math.Min(1.27, .5 * Rate / clapBeat)) * (1 + Math.Max(-.03, Math.Min(.03, miss * .15))); who[i].Step += (speed * q.Rate / Rate - who[i].Step) * .02;
        }

        // ------------------------------------------------------------------ single people

        long nextOne; float lastSide = .5f;
        /// <summary>Somebody calls, whistles, laughs, claps, here and there and never at regular times; often somebody else answers.</summary>
        void Life(float talk, float heat, float joy, float sorrow, float hush, float thin)
        {
            if (clock < nextOne) return; float rest = feel[Air.Rest], full = Clamp((people - 10) / 30), rate = (7 + 7 * heat + 7 * rest + 3 * full + 3 * joy) * (1 - .55f * thin) * (hush > .3f ? .3f : 1) * (talk < .5f ? .75f : 1); float gap = (float)(-Math.Log(1e-3 + Rnd())) * 60 / rate; nextOne = clock + (long)(Math.Max(.35f, Math.Min(14, gap)) * Rate); if (talk < .05f || clock < hold) return; if (loudNow > .5f && Luck(.7f) || feel[Air.Rise] > .12f) return; if (sorrow > .05f && sorrow > joy && clock - lastWord < 3 * Rate) { if (Luck(.3f)) Single(May(angryMan), -4, Side(), R(.1f, .6f), 0); return; }       // nobody whoops while the others sigh, nobody chats while a ball flies far
            float far = Rnd(); far = Luck(.28f) ? far * .12f : .15f + .8f * far; float p = R(.15f, .95f) * (Luck(.72f) ? -Math.Sign(lastSide) : Math.Sign(lastSide)); if (p == 0) p = .3f; lastSide = p; float db = -4.5f + R(-1.5f, 1.5f) + (1 - thin) * 0, r = Rnd(); bool bat = feel[Air.Bat] > .5f, bad = sorrow > .3f && sorrow > joy;
            if (bad && r < .45f) { Single(May(angryMan), db, p, far, 0); if (Luck(.3f)) Single(May(angryMan), db - 1, -p, far, R(.9f, 2)); return; } r = Rnd();
            float a = bat ? .27f : .24f, w = a + (rest > .5f ? .10f : bat ? .22f : .15f), l = w + (rest > .5f ? .15f : .06f), k = l + (rest > .5f ? .14f : .08f), h = k + .10f, o = h + (rest > .5f ? .06f : .16f);
            if (r < a) { int v = Single(May(shout), db, p, far, 0); if (v >= 0 && thin > .3f && Luck(.5f) || Luck(.10f)) Laugh(db - 1, R(1.1f, 1.9f)); else if (Luck(.22f)) Single(May(shout), db, -p, R(.1f, .8f), R(.9f, 2)); }       // a wag, and those round him laugh
            else if (r < w) { Single(May(whoop), db, p, far, 0); if (Luck(.25f)) Few(db, p, R(.4f, .9f)); }
            else if (r < l) Group(May(laugh), db + 1, p, .15f, .1f, 0);
            else if (r < k) Single(May(kids), db, p, far, 0);
            else if (r < h) { bool many = Luck(.5f); int g = Pick(many ? handsMany : handsFew); if (g >= 0) Play(g, One, db - (many ? 3 : 1), p, .15f, many ? .4f + .5f * far : far * .7f, 0, R(.92f, 1.09f), R(.1f, .7f) * pack.All[g].Len / pack.All[g].Rate, R(1, 2.6f), .18f, .7f); rested = 999; }       // some hands, soon over
            else if (r < o) { Single(May(whistle), db - 1, p, far, 0); if (Luck(.32f)) Single(May(whistle), db - 1, -p, R(.2f, .9f), R(.8f, 1.8f)); }
            else { int g = May(Luck(.4f) ? oh : small); if (g >= 0) Play(g, One, db - 3, p, .2f, .35f + .6f * far, 0, R(.94f, 1.06f), Math.Max(0, On(g) - .2f), R(1.2f, 2.4f), .06f, .7f); }       // over there something is going on
        }

        // ------------------------------------------------------------------ somebody sells something

        /// <summary>
        /// THE HAWKERS' WALKS, and the one place to choose them. A letter is a call: A a few rows away, B a section away, C across the park; at the stroke he passes and is on the other side from then on. One of these walks is taken at random.
        /// Change the last line to Walks = OnlyNear, OnlyMiddle or Mixed (of the calls heard about 40 % A, 40 % B, 20 % C).
        /// </summary>
        const string OnlyNear = "A A|A A|AA", OnlyMiddle = "B B|B B|BB", Mixed = "CBA|BC CBA|AB BA|AB BA|BC A|ABC A|AB";
        const string Walks = Mixed;
        /// <summary>So many dB the loud parts of a call lie over the usual level of the people (900 to 3300 Hz): A, B, C. After them how loud these parts are in the file.</summary>
        static readonly float[] OverCrowd = { 11.5f, 9.5f, 6 }; const float FileLevel = -21, Calm = 1.1f;       // Calm: when somebody calls, the people round him are so much quieter than usual (he waits for such a moment, and they turn to him)
        /// <summary>Seconds without a hawker for each call of the last walk: 48 gives 1.2 to 1.5 calls a minute.</summary>
        const float Quiet = 48;

        static readonly string[] paths = Walks.Split(' '); string path = ""; int step, calls, callsAll, man = -1, lastMan = -1, lastCall = -1, side = 1, wasAt; long nextSeller = 15L * Rate, nextCall, sold; bool restWas;
        /// <summary>For tests: a hawker sets out now.</summary>
        public void Hawk() { nextSeller = clock; }
        /// <summary>He comes from far, passes by and goes away on the other side; then nobody is there for a while.</summary>
        void Hawkers(float hush)
        {
            bool rest = feel[Air.Rest] > .5f; if (rest && !restWas && calls == 0 && clock - sold > 75L * Rate && Luck(.8f)) nextSeller = Math.Min(nextSeller, clock + (long)(R(1, 3.5f) * Rate)); restWas = rest; if (calls == 0 && clock < nextSeller || calls > 0 && clock < nextCall) return;
            bool still = loudNow < (calls > 0 ? .11f : .06f) && hush < .2f && feel[Air.Rise] < .1f && feel[Air.Beat] < .5f && want[Air.Pitch] < .5f && feel[Air.Pitch] < .02f && Speaker < .1f && speaking < .3f && !Hold && clock - lastWord > (calls > 0 ? Rate / 2 : Rate * 6 / 5); if (!still) { if (calls > 0 && clock - nextCall > 20L * Rate) { calls = 0; nextSeller = clock + (long)(R(25, 60) * Rate); } return; }
            if (seller.Length == 0) { nextSeller = clock + 60L * Rate; return; } if (calls == 0)
            {   // the one who has been away longest
                double top = -1; man = 0; for (int i = 0; i < seller.Length; i++) { if (i == lastMan && seller.Length > 1) continue; long last = long.MinValue; for (int j = 0; j < seller[i].Length; j++) for (int d = 0; d < 3; d++) last = Math.Max(last, used[seller[i][j][d]]); double s = Math.Min(2000.0 * Rate, clock - last) * (.7 + .3 * Rnd()); if (s > top) { top = s; man = i; } } lastMan = man; string was = path; for (int i = 0; i < 9 && (i == 0 || path == was || Steps(path) > seller[man].Length + 1); i++) path = paths[(int)(Rnd() * paths.Length) % paths.Length]; step = 0; side = Luck(.5f) ? -1 : 1; lastCall = -1; wasAt = 0; callsAll = calls = Steps(path);
            }
            while (path[step] == '|') { side = -side; step++; } int far = path[step++] - 'A';       // side: -1 left, 1 right
            // Of his calls the one whose words have not been heard for longest, rather one that comes from where he may have walked to since the last, and never the same recording soon.
            int[][] mine = seller[man]; int c = 0; double old = -1; for (int i = 0; i < mine.Length; i++) { int at = -side * Math.Abs(from[mine[i][far]]), turn = Math.Abs(at - wasAt); if (turn > 180) turn = 360 - turn; long word = Math.Max(used[mine[i][0]], Math.Max(used[mine[i][1]], used[mine[i][2]])); double s = Math.Min(1500.0 * Rate, clock - word) * (clock - used[mine[i][far]] < 400L * Rate ? .02 : 1) * (.75 + .25 * Rnd()) * (wasAt == 0 ? 1 : 1 - .4 * turn / 180); if (s > old && (i != lastCall || mine.Length < 2)) { old = s; c = i; } } lastCall = c; int k = mine[c][far]; used[k] = clock;
            if (k >= pack.Done || pack.All[k].Len == 0) { calls = 0; nextSeller = clock + 20L * Rate; return; } wasAt = -side * Math.Abs(from[k]);
            int v = Play(k, Sell, OverCrowd[far], 0, 0, 0, 0, R(.99f, 1.01f), 0, 0, .005f, .03f); calls--; float len = pack.All[k].Len / (float)pack.All[k].Rate; if (v >= 0) { who[v].Send = 0; who[v].Turned = from[k] > 0 != side < 0; soldTo = clock + (long)((len - .5f) * Rate); }
            nextCall = clock + (long)((len + R(2, 5.5f)) * Rate); if (calls == 0) { sold = clock; nextSeller = clock + (long)(callsAll * R(Quiet * .6f, Quiet * 1.4f) * Rate); }
        }
        static int Steps(string walk) { int n = 0; for (int i = 0; i < walk.Length; i++) if (walk[i] != '|') n++; return n; }

        // ------------------------------------------------------------------ the beat of the music

        // Clapping in time goes with the music: the beat is taken from what the console has just played, right behind the reading end of its ring. (The band of the modern soundtrack plays the same notes at the same moments.)
        double beatLong = .5 * Rate, beatAt; bool beatSure; volatile Apu chip; Apu chipWas; int chipAt; readonly short[] none = new short[16384]; const int Hop = 480, Hist = 600; readonly float[] onset = new float[Hist]; int hopAt, hopFill, played, playedFrom; double hopSum, hopWas = -9; long hopClock; readonly float[] lagSum = new float[80];
        void Listen(Apu a, int frames)
        {
            short[] s = a != null ? a.Buf : none; int tail = a != null ? a.Tail : 0, count = a != null && a == chipWas ? (tail - chipAt) & 16383 : 0; if (count > frames) count = frames; int from = (tail - count) & 16383; played = count; playedFrom = from; chipWas = a; chipAt = tail; for (int i = 0; i < frames; i++)
            {
                float x = i < count ? s[(from + i) & 16383] * (1 / 16384f) : 0; hopSum += x * x; if (++hopFill < Hop) continue; double e = Math.Log10(hopSum / Hop + 1e-6); onset[hopAt] = (float)Math.Max(0, e - hopWas); hopWas = e; hopAt = (hopAt + 1) % Hist; hopFill = 0; hopSum = 0; hopClock = clock + i + 1; if (hopAt % 100 == 0) Beat();
            }
        }
        /// <summary>Once a second: which step between 0.36 and 0.60 seconds fits the last six seconds of music best, and where its beats lie.</summary>
        void Beat()
        {
            float mean = 0; for (int i = 0; i < Hist; i++) mean += onset[i]; mean /= Hist; double all = 1e-9; for (int i = 0; i < Hist; i++) all += (onset[i] - mean) * (onset[i] - mean); int best = 0; for (int lag = 34; lag < 62; lag++)
            {
                double s = 0; for (int two = 1; two <= 2; two++) for (int i = lag * two; i < Hist; i++) { int a = (hopAt + i) % Hist, b = (hopAt + i - lag * two) % Hist; s += (onset[a] - mean) * (onset[b] - mean); } lagSum[lag] = (float)(s / all); if (best == 0 || lagSum[lag] > lagSum[best]) best = lag;
            }
            beatSure = lagSum[best] > .30f && mean > .001f; if (!beatSure) return; double l = lagSum[Math.Max(34, best - 1)], c = lagSum[best], r = lagSum[Math.Min(61, best + 1)], step = best + (Math.Abs(l - 2 * c + r) > 1e-6 && best > 34 && best < 61 ? .5 * (l - r) / (l - 2 * c + r) : 0); double top = -1, place = 0; for (int p = 0; p < best; p++) { double s = 0, w = 1; for (double t = Hist - 1 - p; t >= 0; t -= step) { int i = (int)(t + .5); s += onset[(hopAt + Math.Min(Hist - 1, i)) % Hist] * w; w *= .93; } if (s > top) { top = s; place = Hist - 1 - p; } }
            double was = beatLong; beatLong = step * Hop; double found = hopClock - (Hist - place - .5) * Hop; if (feel[Air.Beat] < .03f) { beatAt = found; return; } double k = Math.Round((found - beatAt) / beatLong), miss = found - (beatAt + k * beatLong); beatAt = found - miss * .6;       // while people clap the beat moves only a little at a time
        }
    }
}
