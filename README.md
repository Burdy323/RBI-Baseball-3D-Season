# Burdy's R.B.I. Baseball: Season Edition
A full 162-game season, a new computer opponent, online play and a 3D view, built around the original NES cartridge.

**WHAT THIS GAME IS**

Unlike a traditional ROM hack, which changes the cartridge to achieve a desired effect, this project takes a different route. It is a Windows program that runs your own, unmodified R.B.I. Baseball cartridge file and builds everything else around it. Think of the cartridge as the umpire: it still decides where the ball goes, who is safe and who is out. The program wraps a season, a computer manager, real ballparks, multiplayer and a 3D picture around that. As a result, it still plays like the R.B.I. Baseball you know, and your cartridge file is only read, never changed.

**DISCLAIMER**

Claude was used heavily in development. This is an unofficial fan project, so expect a bug here and there. **The cartridge file is not included.** You need your own copy of R.B.I. Baseball (USA), and the game does not start without it.

**VIDEOS**

My YouTube channel: https://www.youtube.com/@CatnipClipart

**FEATURES**

- Full seasons. Play 1986 or 1987 with all 26 major league teams, their real rosters and statistics and the real 162-game schedule, then the league championship series and the World Series.
- You run the club. Set four lineups, a five-man rotation and bullpen roles, make trades, and follow standings, leaders, box scores and player cards.
- Play or simulate. Play your game of the day, or sim a day, a week, a month or the rest of the season. You can also sim the rest of a game you have already started.
- Every player is rated. The 160 men on the cartridge keep their original attributes. Everybody else is rated on the same scale from their real numbers.
- A smarter opponent. The computer manager mixes speeds and corners, leaves bad pitches alone, steals bases, uses its bullpen and pinch hitters, and learns your habits during a game. It only uses the buttons a person has.
- All 26 ballparks of 1986. The walls count: a fly ball that is a homer in one park is an out in another.
- A 3D view. Switch between the classic picture and 3D at any moment of a game. Players have real jersey numbers and period lettering, and caps carry the club logos of 1986.
- Crowd, vendors and a stadium announcer, plus three soundtracks in the 3D view.
- Multiplayer. Play a friend over the internet or in the same house, or share a whole season with up to 26 people.
- Box scores with pitch counts, a pause screen with line-ups and ratings, and exhibitions saved as _.ns7_ files.
- The original cartridge game is still there too, exactly as it shipped.

There are no injuries, and simulated games do not take the ballpark into account.

**WHAT YOU NEED**

- Windows, 64-bit, with .NET Framework 4 (part of Windows 10 and 11)
- A graphics card and driver with OpenGL 3.3
- Your own R.B.I. Baseball (USA) cartridge file, in .nes format
- A keyboard or a controller. Xbox, PlayStation, Switch and USB controllers are recognized when you plug them in.

**INSTALL**

- Put the game folder wherever you like. Keep _RBI Season.exe_, _data_ and _logos_ together in it.
- Copy your _R.B.I. Baseball (USA).nes_ into the same folder, next to _RBI Season.exe_.
- Double-click _RBI Season.exe_. There is no installer.

The game adds a _saves_ folder for your seasons and a _settings.ini_ for your options and buttons.

**GAME MODES**

- _New Season_ - 1986 or 1987, any of the 26 clubs. Seasons save by themselves.
- _Exhibition Game_ - Any two teams of either season
- _Multiplayer_ - A game against a friend, or a season with friends
- _Original Cartridge_ - The game exactly as it shipped
- _Custom ROM_ - Another R.B.I. Baseball ROM with its own teams, as it is or in exhibitions, also online

Before a season or exhibition game you pick your lineup, starter, bullpen and pinch hitters. The cartridge has room for nine batters, four pinch hitters (three with the DH), a starter and three relievers. Set _Players_ to _Watch_ if you want the computer to play both clubs.

A game counts once FINAL is on the screen. If you leave before that, you have to play it again or simulate it.

**CONTROLS**

Every button can be changed under _Controls_, for the keyboard and for each controller.

| Action | Keyboard 1 | Keyboard 2 | Xbox controller |
|---|---|---|---|
| Directions | Arrow keys | W A S D | Pad or left stick |
| A: swing, pitch, throw | X or Space | H | A |
| B: run, pick off | Z | G | X or B |
| Start: time-out | Enter | 1 | Menu |
| Select | Backspace | 2 | LB |
| Fast forward (hold) | Tab | | RT |
| Classic / 3D | V | | Y |
| Game menu | Esc | | View |
| Full screen | F11 or Alt+Enter | | |

Many NES controllers tell Windows that they are an Xbox controller, so the title page asks once which kind it is. On an NES controller A, B, Start and Select are what they say, and Start + Select opens the game menu. You can change the answer under _Controls_, _Kind of controller_.

- _Batting_ - Directions move the batter in the box. Hold A for a full swing, or let go early to check the swing or bunt.
- _Running_ - B + the direction of the next base to advance, A + the direction of the base behind to go back. Right is 1st, Up is 2nd, Left is 3rd, Down is home.
- _Pitching_ - Left/Right move on the mound. A throws, Up+A is slow, Down+A is fast. Left/Right while the ball is on its way curves it. B with runners on is a pick-off throw.
- _Fielding_ - A + a direction throws to that base, A alone throws to first. B + a direction runs the ball there.
- _Substitutions_ - Start calls time, A opens the list, Up/Down choose, A confirms and Start continues.

Fast and slow pitches tire your pitcher twice as much as normal ones.

**THE COMPUTER MANAGER**

The computer manager replaces the cartridge's own computer player in seasons and exhibitions. Its pitching is modeled on strong players at two tournaments, whose games were measured pitch by pitch.

- It aims at the edges of the plate, seldom throws the same speed twice in a row and bends nearly every ball. Now and then it misses and leaves one over the middle.
- At bat it reacts about a fifth of a second late, as people do. **Change speeds and bend the ball late to get it out.**
- It notices whether you chase bad pitches, which side of the plate and which speeds you hit, and how quickly your fielders throw.
- It remembers your pitcher's last eight pitches. Throw the same one again and again and its batters wait for it.
- Its runners steal, depending on what the player did in real life and on how quickly you throw.

_Computer Skill_ has four levels: Rookie, Pro, All-Star and Hall of Fame. Hall of Fame plays about like a tournament player. If you prefer the old opponent, set _Computer Plays Like_ to _The Cartridge_.

**BALLPARKS**

_Ballpark_ on the page before the game chooses where you play:

- _Auto_ - Every game in the home club's own park
- _A park's name_ - Always that park
- _Original Park_ - Always the cartridge's own park

The parks work in the classic picture and in 3D. They are scaled to the size of the cartridge's field.

_Time of Day_ below it chooses a day or a night game for the modern 3D view. _Auto_ follows the calendar in a season: mostly nights during the week, days on Sunday. Wrigley Field is always played by day, because it had no lights before 1988, and the three domes have no day or night.

**MULTIPLAYER**

Everybody needs the same version of the game, the same _data_ folder and their own cartridge file. The game never sends the cartridge or any part of it to anybody.

_A game against a friend_

- Choose _Play a Game Online_ and send your friend the code. They choose _Join a Game_ and type it in.
- Each of you has your own view, so one can play in 3D and the other on the classic picture.
- If the connection breaks, the game waits and continues by itself.

_A season with friends_

- One of you begins a new league under _Seasons with Friends_ and gets a code. The others join with it and take a free club. The computer manages the rest.
- The league moves one week at a time. Play or simulate your games whenever you have time, then choose _Advance_. When everybody has advanced, the next week begins.
- If somebody does not come, the league can continue without them for a week or hand their club to the computer.

Online play works right away, over the internet and in the same house. There is nothing to set up: the game comes with the address of my relay, a small server where the games find each other. Everybody shares it and it has a daily limit. If that is reached, online play over the internet pauses until midnight UTC, and shared seasons are not lost.

If you would rather use a relay of your own, you can set one up on a free Cloudflare account in about ten minutes. [relay/README.md](relay/README.md) explains every step. Everybody you play with then enters its address under _Multiplayer_, _Connection_.

Anybody who knows a code can join, so only give it to friends.

**SETTINGS**

Everything can be changed in the game under _Settings_. These are the ones most players may want to change:

| Setting | Default | Meaning |
|---|---|---|
| _Soundtrack_ | Broadcast Band | Music in the 3D view: Classic, Ballpark Organ or Broadcast Band |
| _Crowd Noise_ | 70 | Crowd, vendors and announcer in the 3D view. Off silences all of them. |
| _Start Games In_ | Classic | Classic picture or 3D |
| _3D Style_ | Modern | Modern has newly modeled players and parks. 8-Bit turns the original sprites into rounded bodies. |
| _3D Batting Camera_ | Wide | Wide, or NES Zoom for the console's closer view |
| _3D Anti-Aliasing_ | 4X | Off, 2X, 4X or 8X |
| _3D Ambient Occlusion_ | Medium | Off, Low, Medium or High |
| _Computer Skill_ | Pro | Rookie, Pro, All-Star or Hall of Fame |
| _Computer Plays Like_ | A Smart Manager | The new computer manager, or the cartridge's own |
| _10-Run Mercy Rule_ | On | Ends lopsided games early, as on the cartridge |
| _Show Season Stats at Bat_ | On | Shows the season's numbers instead of the real-life ones |

In a shared season, the league decides the skill, the opponent, the mercy rule and the numbers at bat.

You can also change some of the looks yourself:

- _logos_ - Add a PNG with a clear background, named after the club (BOS.png, NYN.png, CHA.png ...), to replace its logo. A second file such as TOR_cap.png is used for the cap and helmet only.
- _data\skins.txt_ - The skin tone of every player, from 1 (fair) to 6 (deep brown). Changes count from the next start.

**UPDATING**

The game looks for a new version on the relay when the title page is open, downloads it and offers to install it. Your seasons, settings, buttons and cartridge file are not touched. If you switch to a relay of your own, you no longer get my updates automatically. The version number is at the bottom of the title page.

**TROUBLESHOOTING**

- _The game asks for your .nes file_ - Put R.B.I. Baseball (USA) in the same folder as _RBI Season.exe_. The file name does not matter, but it has to be the USA version.
- _"OpenGL 3.3 is needed"_ - Update your graphics driver.
- _"Modern 3D is not possible on this graphics card"_ - The game uses the 8-bit 3D style instead. The classic picture works too.
- _The 3D view is not smooth_ - Lower _3D Anti-Aliasing_ and _3D Ambient Occlusion_ first. On a slow PC the game also lowers the graphics by itself.
- _Your friend's game does not show up in the same house_ - Allow the game on private networks if Windows asks. _Host on This PC_ under _Connection_ shows the address to type in.
- _A save is refused as damaged_ - Go back to a copy of it, if you have one. It is worth copying the _saves_ folder from time to time.
- _"Something went wrong and the game has to close"_ - The details are in _error.txt_, next to _RBI Season.exe_.

When you report a problem, send _error.txt_ if there is one, the version number, and what was happening in the game at the time.

**GOOD TO KNOW**

- Play a season in one window at a time.
- Before you give somebody a copy of your game folder, take out your cartridge file, the _saves_ folder and _settings.ini_.
- Single player needs no internet connection. The game only goes online for multiplayer and to look for updates.
- In a live online game the two PCs connect directly if they can, which means they learn each other's internet address. Switch _Direct Connection_ off under _Connection_ if you do not want that.
- _README.txt_ has more detail on every part of the game.

**FOR DEVELOPERS**

The game is written in C# and builds with the compiler that comes with Windows, so there is nothing to install:

`powershell -ExecutionPolicy Bypass -File build.ps1`

- _src\Nes_ - The console: processor, picture, sound and cartridge
- _src\Game_ - Seasons, simulation, player ratings and the computer manager (_Brain*.cs_)
- _src\App_ - Menus, controls, sound and the 3D view
- _src\Parks_ - The ballparks
- _src\Net_ - Multiplayer
- _src\Tools_ - Test programs
- _relay_ - The Cloudflare relay and its setup script
- _tools\build_data.py_ - Builds the player and schedule files in _data_
- _publish.ps1_ - Builds a new version and sends it to the relay
- _github.ps1_ - Sends the source and data of that version to GitHub

**CREDITS AND THIRD-PARTY MATERIAL**

- Schedules: The information used here was obtained free of charge from and is copyrighted by Retrosheet. Interested parties may contact Retrosheet at 20 Sunset Rd., Newark, DE 19711.
- Statistics: Lahman Baseball Database, Sean Lahman and the Society for American Baseball Research, [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). The player files in _data_ are derived from it.
- Crowd: free recordings (CC0 or public domain), listed in _data\crowd_credits.txt_
- Announcer and vendors: synthetic voices made with Kokoro-82M (Apache License 2.0)
- The optional smoothed 3D edges follow the xBR idea by Hyllian.
- The letter logos were drawn after the pictures on SportsLogos.Net.

R.B.I. Baseball is a product of its owners, and club names and logos belong to their clubs. This is a fan project and is not connected with or endorsed by any of them.
