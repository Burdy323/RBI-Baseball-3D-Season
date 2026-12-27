using System;
using System.Collections.Generic;
using System.IO;
using RbiSeason.Game;

namespace RbiSeason.Net
{
    /// <summary>Somebody in a room.</summary>
    public sealed class Member { public int Id; public string Name = "", Status = ""; public bool Online; }

    public enum RoomState { Offline, Connecting, Online, Refused }

    /// <summary>
    /// A place on the relay (or on a PC in the house) where two or more players meet. Works on its own thread and connects again by itself for as long as it is open.
    /// Everything it has to say is handed over in Poll, on the thread that calls it (the program's own, once a picture).
    /// </summary>
    public interface IRoom : IDisposable
    {
        string Address { get; } string Code { get; } RoomState State { get; }
        /// <summary>Why it does not work, for the player: upper case, at most 70 characters; "" when all is well. ErrorCode: the relay's number (section 4), 0 none.</summary>
        string Problem { get; } int ErrorCode { get; }
        /// <summary>My number in this room, -1 before the first welcome.</summary>
        int Me { get; } bool Creator { get; } bool Locked { get; }
        List<Member> Members { get; } Member Find(int id);
        /// <summary>Round trip to the relay in seconds, 0 not known.</summary>
        double Rtt { get; }
        void Say(string status);
        /// <summary>To one member (255: all others), in order, nothing lost while both are connected. Nothing happens when one of them is not.</summary>
        void Send(int to, byte[] data);
        /// <summary>Next message from somebody. May be called from any thread; Poll does not take messages away.</summary>
        bool Receive(out int from, out byte[] data);
        void Admin(int op, int member);
        /// <summary>A live game runs: keep-alive every 5 s instead of 25.</summary>
        bool Busy { set; }
        void Poll();
    }

    /// <summary>The logs of a league as the room sees them. All calls come from inside IRoom.Poll.</summary>
    public interface ILog
    {
        int Count(int author); byte[] Get(int author, int seq);
        /// <summary>Entries of another member, or my own ones that this PC does not have. first may be below Count (then the rest counts); a gap is ignored.</summary>
        void Take(int author, int first, List<byte[]> entries);
        /// <summary>The room has so many of my entries.</summary>
        void Stored(int count);
        /// <summary>My log in the room is not the beginning of mine: another PC has written in it. The room's entries follow through Take after Reset(author) ... until Count is stored; then the league puts its own unsent ones behind them.</summary>
        void Forked(int stored);
        void Welcome(int me, List<Member> members);
    }

    /// <summary>Everything both PCs need to begin (or take up) one live game.</summary>
    public sealed partial class LiveSetup
    {
        public CartSetup Cart; public int Year; public string ParkCode = "";       // "" the cartridge's own park
        public int HostSide;                          // 0 the host has the visitors, 1 the home club
        public uint Session;                          // random; a new one each time a game is begun or taken up
        public string Title = "";                     // for the page header, such as MAY 14 or EXHIBITION
        public byte[] Resume; public int ResumeFrame; // snapshot, null: from the first pitch
        // Save(BinaryWriter) and static Load(BinaryReader, Func<int, League>) are in LivePack.cs (builder B)
    }

    public enum LiveEnd { Finished, Left, Suspended, Broken }
}
