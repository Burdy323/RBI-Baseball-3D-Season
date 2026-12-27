R.B.I. BASEBALL - SEASON EDITION
================================

Your R.B.I. Baseball cartridge with a full 162-game season around it, as a
Windows program. The games you play run on the original cartridge program;
seasons, simulation, menus and the 3D view are new.


START
-----
Double-click "RBI Season.exe". Nothing has to be installed.

Keep these together in one folder:
  RBI Season.exe
  R.B.I. Baseball (USA).nes   your own cartridge file. It is only read, never
                              changed, and nothing from it is in the program.
  data\                       players, teams, schedules and shirt numbers of 1986
                              and 1987, the crowd and the announcer
  logos\                      pictures for four clubs' caps (see TEAM LOGOS)

The program adds a "saves" folder for your seasons and a "settings.ini" for
your options and buttons.


WHAT IS IN IT
-------------
NEW SEASON          1987 or 1986, all 26 major league teams with their real
                    rosters, statistics and the real 162-game schedule, then
                    league championship series and World Series (best of 7).
                    Each day you can play your game or simulate it, or sim a
                    day, a week, a month or the rest of the season.
                    Four lineups (against right- and left-handed starters,
                    with and without the DH), a five-man rotation, bullpen
                    roles, trades, standings, leaders, box scores, player
                    cards next to the real statistics.
EXHIBITION GAME     Any two teams of either season.
ORIGINAL CARTRIDGE  The game exactly as it shipped.
CUSTOM ROM          Another R.B.I. Baseball ROM with teams of its own.

BEFORE A GAME, the page with the two teams can show the line-ups or the bench
and the bullpen, and the 1986/87 statistics, this season's, or the ratings.
ROSTERS lists everybody on both clubs. CHANGE THE LINEUP sets the batting order
and the positions, in exhibitions and online too.

START stops the game and shows the box score, both line-ups and who can still
come in, with statistics and ratings. START again continues; A opens the
cartridge's list for changes.

CONTACT, POWER AND SPEED of the batter and VELOCITY, BREAK AND STAMINA of the
pitcher stand under their numbers during the game.

THE BOX SCORE has doubles, triples and the pitches each hitter saw and each
pitcher threw. After an exhibition, also online, SAVE AS .NS7 writes the end of
the game as a Nestopia save state into "saves\ns7", with a name such as
EXPOS-at-PHILLIES-2026-12-26-20-53.ns7. A game whose rest was simulated has no
such state.

CUSTOM ROMS. Choose a .nes file under CUSTOM ROM; it is copied into the folder
"custom roms". You can play it as it is. If its rosters are in the same place as
in the original, its ten teams can also be used in exhibitions, offline and
online: SEASON on the team page has it as a third choice. Both players need the
same file. The club names are read from the ROM, and real players of any season
from 1901 on are recognised by name and numbers ("data\players.dat"), with their
full names and the positions they played. Other club names can be put in the
text file of the same name beside the ROM. A line such as "7.2; LF" there puts
the second hitter of club 7 in left field for good. Seasons always use
your original cartridge.

PICTURE SHAPE under SETTINGS can stretch the classic view over a 16:9 screen.

In a season game, the game menu can also simulate the rest from where you are.
Between innings and pitches you manage on the cartridge as usual: it holds
nine batters, four pinch hitters (three with the DH), a starter and three
relievers. You pick them on the page before the game.

Rest matters in simulated games: a starter wants three full days off. On less
he leaves earlier and is hit harder. Relievers show TIRED after heavy use.
Trades are one for one, and the other clubs want fair value. A trade leaves the
rest of your lineups and rotation as you set them.
There are no injuries.

ATTRIBUTES. The 160 men on the cartridge keep the attributes its makers gave
them. Everybody else is rated on the same scale from his real numbers, with
those 160 as the examples: similar numbers, similar attributes. Contact follows
the batting average, power the home runs, speed the steals, pitch speeds the
strikeouts, walks and earned runs. Whoever starts a game has a starter's arm,
also a man who mostly relieves.

THE COMPUTER MANAGER plays the computer's side in seasons and exhibitions. It
is made after the Lua script "rbi_ai.lua" and replaces the cartridge's own
computer player. At bat it judges where a pitch will cross the plate, leaves
bad ones alone and times its swing. It mixes speeds and corners, saves its
pitchers' arms, brings in relievers and pinch hitters, goes the shortest way to the ball (it knows the walls of every
ballpark) and throws where an out is likely. It uses only the buttons a person
has, and it learns during a game: whether you chase bad pitches, which side of
the plate and which speed you hit, how quickly your fielders throw. It also
remembers your pitcher's last eight pitches: throw the same one again and again
and its batters wait for it, so mix them.

Its pitching follows strong players at two tournaments, whose games were
measured pitch by pitch. It aims at the edges of the plate or just off them,
seldom throws the same speed twice in a row and bends nearly every ball, some
only late on their way. Now and then it misses its spot and leaves one over the
middle, more often on the easier levels. It does not see more than you do: at
bat it reacts about a fifth of a second late, as people do, so a ball that
breaks or drops late fools it. Change speeds and bend late to get it out.

When it hits a fly or a pop-up, its batter runs on past first while the ball is
in the air, and with two outs every runner goes. Drop it and he is on second.

The starters of its rotation do not pitch in relief, so that they are fresh for
their next start. Only in the playoffs, and late in the season in games that
can decide a race, one rested starter sits in the bullpen for a close game.

Its runners steal: how often depends on what the man did in real life, how fast
he is and how quickly you have thrown after runners in this game. Throw at once
to second, and again when the pitcher has cut the ball off, and the slower ones
are out. Now and then a pitcher loses the plate for a batter, and more often one
who walked many in real life. Leave those pitches alone and you walk.

COMPUTER SKILL decides how often it errs. ROOKIE is
the easiest, HALL OF FAME plays about like a tournament player.
COMPUTER PLAYS LIKE, in the settings and on the page before the game, has two
choices: A SMART MANAGER (this one) or THE CARTRIDGE (the old opponent). The
original cartridge game is not touched.

PLAYERS: WATCH on the page before the game lets the computer play both clubs.
Its hitters then miss about as often as big leaguers, whatever the skill, so
that a watched game ends near 4 runs a club and does not drown everybody else's
statistics.

COMPUTER SKILL, COMPUTER PLAYS LIKE, the mercy rule and the numbers shown at
bat can be changed in the middle of a game and count at once.

Seasons are saved by themselves, in "saves". A game counts as soon as FINAL
stands on the screen; a game you leave before that has to be played again or
simulated. Play a season in one window at a time. A damaged save is recognised
and refused with a message; copy the files from time to time if you want a
backup.


UNIFORMS
--------
Every club wears its own two colours, and the menus show the same two. The
Angels, Red Sox, Tigers, Twins, Astros, Mets, Cardinals and Giants look as they
do on the cartridge; the other 18 clubs are done the same way, in the colours
the console can show. When two clubs would look alike, the visitors change
their shirts to grey or white.


BUTTONS
-------
Every button can be changed under CONTROLS, for the keyboard and for each
controller. Xbox, PlayStation, Switch and USB controllers are recognised when
you plug them in, also while the program runs.

                      Keyboard 1     Keyboard 2     Xbox controller
  Directions          arrow keys     W A S D        pad or left stick
  A  swing/throw      X or Space     H              A
  B  run/pick off     Z              G              X or B
  Start  time-out     Enter          1              Menu
  Select              Backspace      2              LB
  Fast forward        Tab (hold)                    RT (hold)
  Classic / 3D        V                             Y
  Game menu           Esc                           View
  Full screen         F11 or Alt+Enter

Many NES controllers tell Windows that they are an Xbox controller. The title
page therefore asks once which kind it is. On an NES controller A, B, Start
and Select are what they say, and Start + Select opens the game menu. You can
change the answer under CONTROLS: KIND OF CONTROLLER.

Batting     Directions move the batter in the box. A swings: hold it for a
            full swing, let go early to check the swing or bunt.
Running     B + the direction of the next base: advance.
            A + the direction of the base behind: go back.
            (Right 1st, Up 2nd, Left 3rd, Down home)
Pitching    Left/Right move on the mound. A throws, Up+A slow, Down+A fast.
            Left/Right while the ball is on its way: curve.
            B with runners on: pick-off throw.
            Fast and slow pitches tire the pitcher twice as much.
Fielding    A + direction throws to that base, A alone to first.
            B + direction runs the ball there.
Changes     Start calls time. Then A opens the list, Up/Down choose,
            A confirms, Start continues.


MULTIPLAYER
-----------
Two people play a game over the network, or up to 26 people share a season.
Choose MULTIPLAYER on the title page.

What everybody needs:
  - this program, in the same version, with the same "data" folder,
  - his own cartridge file. The program never sends the cartridge or parts of
    it to anybody.

A GAME AGAINST A FRIEND
  1. You choose PLAY A GAME ONLINE and get a code, for example DWK-DF4.
  2. Your friend chooses JOIN A GAME and types the code. In the same house he
     needs no code as long as you have no relay, or have switched HOST ON THIS
     PC on under CONNECTION: then your game is in his list by itself.
  3. Both choose club, starter, bullpen and pinch hitters, then PLAY BALL.
     When both are ready the game begins.
  Each of you bats, pitches and fields with his own buttons and has his own
  view: one can play in 3D and the other on the classic picture. In the game
  menu you can ask to simulate the rest; it is done when both agree.
  If the connection breaks, the game waits and continues by itself. If one of you
  closes the program, the game is kept for a day: choose CONTINUE AGAINST ...
  within that time. Leaving a game against a friend through the menu ends it.

A SEASON WITH FRIENDS
  1. One of you chooses SEASONS WITH FRIENDS, BEGIN A NEW LEAGUE: 1986 or 1987,
     the rules, a name. He gets a code of eight characters.
  2. The others choose JOIN A LEAGUE WITH A CODE and take a club that is still
     free. The computer manages all other clubs. Somebody who comes later takes
     over a club from the first day of the week the league is in.
  After that it is the season you know, with everybody in the same standings.

  The league moves one week at a time, from Monday to Sunday:
  - Play or simulate your games of the week, one after the other, whenever you
    have time. SIM REST OF THE WEEK does all that are left against the
    computer; those against other managers stay open.
  - When you are through, choose ADVANCE. Then you wait for the others. If you
    still have games open, the program simulates them first, but asks before.
    Advancing cannot be taken back.
  - When all managers have advanced, the week is over: the rest of the league
    has played its games too, and the next week begins. A page shows how the
    week went for you and the others, all results, the standings and whom you
    play next. You find it again under MANAGERS, THE LAST WEEK.
  You always see on the season page how many games you have left, who has
  advanced already and for whom the league waits. The results of the others stay
  hidden until the week is over, only their wins and losses are shown.

  Two of you meet: play that game live at any time of the week when both are
  there. The one who chooses it first invites the other. Or leave it for later
  in the week, or ask to simulate it, which needs the other's yes. If it is
  still open when both of you have advanced, it is simulated. A live game that
  was broken off can be finished until then; simulated, it continues from where it
  stood.

  You need no connection to play your week and to advance. What you have done is
  sent by itself the next time the program is connected.

  Somebody does not come: advance first, then choose him under MANAGERS.
  - CONTINUE WITHOUT HIM THIS WEEK simulates the games he has open, and the league
    continues. When he is back he plays the league's week like everybody else.
    Games he has finished without a connection still count when they arrive, so
    a result and the standings of a past week may change then.
  - HIS CLUB TO THE COMPUTER is for good. His results stay.
  With two managers, or if you made the league, you decide that alone.
  Otherwise more than half of the other managers must want it. When your
  program has not seen him for seven days or more, you alone may decide it as
  well, so that friends who have stopped cannot hold up the others. A vote to
  give his club to the computer runs out when he plays on.

  COMPUTER SKILL, COMPUTER PLAYS LIKE, the mercy rule and the numbers at bat
  are rules of the league, the same for everybody. The one who made the league
  can change them under MANAGERS, THE LEAGUE.

  Trades need the connection, also those with the computer's clubs; a trade
  with another manager needs his yes as well. After the last week the
  postseason begins at once. If you meet another manager there, play live or
  agree to simulate.

  Instead of WEEK BY WEEK the maker of a league can choose the pace EVERYBODY AT
  HIS OWN PACE: then nobody waits, everybody has his own calendar, and games
  between two managers are put aside under MANAGERS, OPEN GAMES until both play
  them live or agree to simulate them. Two more rules belong to that pace: what
  happens to such games, and DAYS APART, how many days one manager may be ahead
  of the others.

THE MEETING PLACE
  The programs find each other at a meeting place. There are two kinds:
  - In one house nothing has to be set up. The PC that makes the game or the
    league is the meeting place. A league on it can be reached from the moment
    it is opened there until the program is closed. If Windows asks whether the
    program may use the private network, allow it. CONNECTION, HOST ON THIS PC
    shows the address, should a PC not find the game by itself.
  - Over the internet you need a relay: a small program on a free Cloudflare
    account. One person sets it up once, see the README in the folder "relay".
    Its address is the one line in data\relay.txt and can be changed under
    MULTIPLAYER, CONNECTION. Give your friends the address, or a copy of the
    game folder. Take three things out of the copy first: your cartridge file,
    the folder "saves" and "settings.ini". In "saves" lies your own place in
    games and leagues. If it is copied all the same, the program notices that
    it comes from another PC: a place in a single game is not used there, and
    for a league it asks whose it is. A league waits on the relay, so it does
    not matter whose PC is on.
  A league stays where it was made: one that began in the house cannot be moved
  to a relay later.

WHAT IS SENT
  - To the relay: the names you typed, the codes, lineups, results with their
    box scores and trades. The buttons of a live game only pass through it. It
    keeps a league for 400 days after the last visit, the room of a single game
    for one day.
  - To the other player in a live game: the same buttons. If it works, they go
    straight from PC to PC, which is faster. For that the two PCs learn each
    other's internet address, and the program asks a public server of
    Cloudflare or Google what its own address is. If you do not want that,
    switch DIRECT CONNECTION off under CONNECTION.
  Everybody who knows a code can join, so give it only to friends. The maker of
  a league can shut the door: MANAGERS, THE LEAGUE, NEW MANAGERS MAY JOIN.
  Your leagues are also in "saves\online" on your own PC.


UPDATES
-------
When the title page is open the program asks the relay whether there is a newer
version and fetches it by itself. Then it offers to install it: the program
closes and opens again, and that is all. LATER installs it at the next start.
Seasons, settings, buttons and your cartridge file are not touched. If you have
changed "data\skins.txt" or a logo yourself, your file stays, unless the new
version changed the same file; then yours is kept beside it with ".yours" behind
its name. The version before lies in the folder "update".
Nothing is fetched during a live game. The version is at the bottom of the title
page. Without a relay address there are no updates.


THE BALLPARKS
-------------
All 26 ballparks of the 1986 season are built in, for the classic picture and
for 3D alike. BALLPARK on the page before the game chooses where you play:

  AUTO           every game in the home club's own park
  a park's name  always that park
  ORIGINAL PARK  always the cartridge's own park

American League: Fenway Park, Memorial Stadium, Anaheim Stadium, Comiskey Park,
Cleveland Stadium, Tiger Stadium, Royals Stadium, County Stadium, the Metrodome,
Yankee Stadium, the Oakland Coliseum, the Kingdome, Arlington Stadium and
Exhibition Stadium.
National League: Fulton County Stadium, Wrigley Field, Riverfront Stadium, the
Astrodome, Dodger Stadium, Olympic Stadium, Shea Stadium, Veterans Stadium,
Three Rivers Stadium, Jack Murphy Stadium, Candlestick Park and Busch Stadium.

The parks are drawn together to the size of the cartridge's field, but their
walls count: a ball bounces off the wall where it really stood or has to clear
its height, so a fly ball that is a homer in one park is an out in another.
Fenway's hand-operated scoreboard and the electronic boards show your own game.
Advertisements and brand names were left out.
Simulated games do not know about ballparks.

TIME OF DAY chooses a day or a night game. It is seen in the modern 3D view.
AUTO follows the calendar in a season: mostly nights during the week, days on
Sunday, nights in the postseason. Wrigley Field is always played by day,
because it had no lights before 1988. The Metrodome, the Kingdome and the
Astrodome are indoors and have no day or night.


THE 3D VIEW
-----------
Press V (Y on an Xbox controller) at any time to change between the classic
picture and 3D. Both show the same running game: the cartridge decides where
everybody is and what happens, 3D only draws it.

There are two styles, chosen under SETTINGS, 3D STYLE:

  MODERN   Newly modelled players with the round build of the original ones,
           in a modern ballpark with mown grass, raked dirt, a padded wall and
           a scoreboard that shows the real line score. The cameras stand
           where the console has them and show more to the left and right on a
           wide screen. At bat, two windows show first and third base.
  8-BIT    Every sprite becomes a rounded body of the same pixels and colours,
           seen by the console's own camera.

SETTINGS has
  3D STYLE                     MODERN or 8-BIT
  3D BATTING CAMERA (MODERN)   WIDE, or NES ZOOM for the console's closer view
  3D ANTI-ALIASING             OFF, 2X, 4X, 8X
  3D AMBIENT OCCLUSION         OFF, LOW, MEDIUM, HIGH
  3D EDGES (8-BIT)             8-BIT PIXELS or SMOOTHED

If the picture is not fluid, lower 3D ANTI-ALIASING and 3D AMBIENT OCCLUSION
first. If the graphics card cannot run the modern style, the program says so
and uses the 8-bit style.

SLOW PC. When a game shows fewer than 27 pictures a second, the program lowers
the 3D graphics by itself, step by step, and says so; if nothing helps it goes
over to the classic view. Your settings stay as they are: they count again when
you change the 3D graphics settings or start the program anew. In a game against
another player the speed is kept as well as possible even with few pictures, and
the line at the top tells whose PC is slow.

TEAM LOGOS (3D, MODERN). Caps, helmets, the score display and the pennants over
the scoreboard carry the clubs' logos of 1986. The cap colours are still those
of the cartridge. The letter logos are drawn by the program. The picture logos
of Baltimore, Cleveland, Milwaukee and Toronto are read from the folder
"logos"; without the file the club shows a plain badge with its initial. You can
replace any club's logo: put a PNG with a clear background there, named after
the club (BOS.png, NYN.png, CHA.png ...). A second file such as TOR_cap.png is
used for cap and helmet only.

JERSEYS (3D, MODERN). Every player wears the number and, if his club did so in
that season, the last name he had on his back in 1986 or 1987, in his club's own
lettering. Clubs that played without names show only the number. The shirt
colours are those of the cartridge. The numbers are in "data\numbers.txt".

SKIN TONES (3D, MODERN). Every player has the skin tone of the real man, in six
steps, set by eye from photographs and baseball cards. If one looks wrong to
you, open "data\skins.txt" and change the number in front of his name (1 fair
to 6 deep brown); it counts from the next start. The classic view and the 8-bit
style keep the cartridge's one skin colour.

SOUND (3D VIEWS). SETTINGS has three soundtracks: CLASSIC is the cartridge's own
music, BALLPARK ORGAN and BROADCAST BAND play the same tunes on other
instruments. CROWD NOISE turns on the stands, who answer what happens on the
field, the vendors with their peanuts and hot dogs, and the stadium announcer,
who calls every hitter and every new pitcher. At OFF all of them are silent.
The classic view always sounds like the cartridge.

The console can only draw eight sprite tiles on a line and drops the others.
The 3D view draws them all, so players never flicker out.


BUILDING IT YOURSELF
--------------------
The source is in "src". This builds the program with the compiler that is part
of Windows:
  powershell -ExecutionPolicy Bypass -File build.ps1
"tools\build_data.py" made the files in "data" from the tables in "downloads".


CREDITS
-------
Schedules: The information used here was obtained free of charge from and is
copyrighted by Retrosheet. Interested parties may contact Retrosheet at
20 Sunset Rd., Newark, DE 19711.

Statistics: Lahman Baseball Database, Sean Lahman and the Society for American
Baseball Research, CC BY-SA 3.0. The files in "data" are derived from it.

The optional smoothed 3D edges follow the xBR idea by Hyllian.

The crowd is made from free recordings (CC0 or public domain), listed in
"data\crowd_credits.txt". The announcer and the vendors are synthetic voices
made with Kokoro-82M (Apache License 2.0).

The letter logos were drawn after the pictures on SportsLogos.Net. Club names and
logos belong to their clubs.

R.B.I. Baseball is a product of its owners. This is a private, unofficial
project for people who own the cartridge.
