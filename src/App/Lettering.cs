using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace RbiSeason.App
{
    /// <summary>
    /// Names and numbers of the backs of the 26 clubs as they were sewn on in 1986 and 1987, measured on photos of shirts that were worn in games. Every letter is drawn from own strokes and points: no font is needed on the computer and none comes with the program.
    /// A letter is 100 high. Most are strokes along the middle of the cloth; the face of a club says how broad they are, how wide the letters, and whether corners are cut at 45 degrees or round. Numerals that follow no such rule are outlines, point by point.
    /// </summary>
    static class Lettering
    {
        // ------------------------------------------------------------------ faces

        /// <summary>S, H: breadth of upright and level strokes; K: size of the cut (or round) corners; W: width against the table; Gap: between two letters; Inlay: a line of the other colour runs along the strokes.</summary>
        sealed class Face { public double S, H, K, W = 1, Gap = 10; public bool Round, Inlay; public Dictionary<char, string> Signs; }

        // Strokes "x,y x,y ..." between bars. x: L left edge, l middle of the left upright, c middle, r middle of the right upright, R right edge, h its left edge, p and q the edges of an upright in the middle; y: T top, t middle of the top bar, m 50, n lower edge of the top bar, b middle of the bottom bar, B bottom; +n and -n behind them.
        // * a cut or round corner, *n one of this size. In front: # a closed line, / a slanting stroke with level ends, ~ a line with bends whose slanting ends are cut level, = a solid piece, o a hole in it, ^ slanting strokes that go up and down without a break (*n behind a turn: half the breadth of its flat end), i a stroke that is only there for the inlaid line. The first number is the width.

        // The Rawlings cut: 45 degree corners outside and in, a 2 with a level step, no feet
        const string Athletic = @"
0 58|#l,t* r,t* r,b* l,b*
1 24|=R,T 14,T L,18.5 L,28.5 h,28.5 h,B R,B
2 58|l,t+18 l,t* r,t* r,50* l,50* l,b R,b
3 58.5|l,t+17 l,t* r,t* r,m* c-4,m|c-4,m r,m* r,b* l,b* l,b-17
4 62|=35,T R-8,T R-8,61.6 R,61.6 R,77.4 R-8,77.4 R-8,B h-8,B h-8,77.4 L,77.4 L,58|oh-8,n+10 h-8,61.6 n+.5,61.6
5 58.5|R,t l,t l,45.7 r,45.7* r,b* l,b* l,b-17
6 58|r,t+17 r,t* l,t* l,b* r,b* r,50* l,50
7 58|L,t R,t|=R,T R,25 20,B L+2,B 42,20 42,T
8 58.5|#l,t* r,t* r,50* l,50*|#l,50* r,50* r,b* l,b*
9 58.5|l,b-17 l,b* r,b* r,t* l,t* l,51.5* r,51.5";
        // the same with feet under the 1 and the 4 and a tick on the 2
        const string Footed = Athletic + @"
1 30|=R-6,T 14,T L,18 L,27 h-6,27 h-6,84 L,84 L,B R,B R,84 R-6,84
2 57|l,t+18 l,t* r,t* r,50* l,50* l,b r,b r,b-14.5
4 60|=33.7,T R-7.6,T R-7.6,53.6 R,53.6 R,69.4 R-7.6,69.4 R-7.6,85.5 R,85.5 R,B 30,B 30,85.5 h-7.6,85.5 h-7.6,69.4 L,69.4 L,51|oh-7.6,n+8.5 h-7.6,53.6 n+1,53.6";
        // Kansas City 1987: only the 1 has a foot
        const string Kansas = Athletic + @"
1 33|=14,0 26,0 26,83 33,83 33,100 0,100 0,83 6.5,83 6.5,28 0,28 0,18";
        // Pittsburgh on the road: broader cloth
        const string Heavy = Athletic + @"
7 58|L,t R,t|=R,T R,25 31.6,B 14,B 41,20 41,T";
        // The Wilson cut: small cuts outside, square holes, feet under 1, 4 and 7, a tick on the 2, a hanging end on the 7
        const string Wilson = @"
0 62|=9,0 53,0 62,9 62,91 53,100 9,100 0,91 0,9|o19,19.5 43,19.5 43,80.5 19,80.5
1 40|=9.5,0 29.5,0 29.5,80.5 40,80.5 40,100 0,100 0,80.5 10.5,80.5 10.5,24.5 0,24.5 0,10
2 62|=9,0 53,0 62,9 62,48.5 52,59 19,59 19,80.5 43,80.5 43,73 62,73 62,100 0,100 0,50 10,39.5 43,39.5 43,19.5 19,19.5 19,27.5 0,27.5 0,9
3 62|=9,0 53,0 62,9 62,43 55,50 62,57 62,91 53,100 9,100 0,91 0,73 19,73 19,80.5 43.5,80.5 43.5,58.5 31,58.5 31,39.5 43.5,39.5 43.5,19.5 19,19.5 19,27.5 0,27.5 0,9
4 66|=29,0 56,0 56,51 66,51 66,70 56,70 56,81 66,81 66,100 31,100 31,81 38,81 38,70 4,70 0,46|o38,21 38,51 16,51
5 61|=0,0 61,0 61,19.5 19,19.5 19,36.5 49,36.5 60,47 60,91 51,100 9,100 0,91 0,74 19,74 19,80.5 41,80.5 41,55.5 10,55.5 0,45
6 62|=9,0 53,0 62,9 62,25 45,25 38,19.5 19.5,19.5 19.5,39.5 52,39.5 62,49 62,91 53,100 9,100 0,91 0,9|o19.5,59 42.5,59 42.5,80.5 19.5,80.5
7 65|=0,0 65,0 65,20 38,79.5 48,79.5 48,100 7,100 7,79.5 16.5,79.5 43,20 20.5,20 20.5,29.5 0,29.5
8 62|=9,0 53,0 62,9 62,43.5 57,49.5 62,55.5 62,91 53,100 9,100 0,91 0,55.5 5,49.5 0,43.5 0,9|o19,19.5 43,19.5 43,40 19,40|o19,59.5 43,59.5 43,80.5 19,80.5
9 62|=9,0 53,0 62,9 62,91 53,100 9,100 0,91 0,75 17,75 24,80.5 42.5,80.5 42.5,60.5 10,60.5 0,51 0,9|o19.5,19.5 42.5,19.5 42.5,41 19.5,41";
        // the same made by Sand-Knit (White Sox and Milwaukee 1986, Kansas City 1986): the foot of the 1 is shorter, the ends of 6 and 9 are square
        const string Sand = Wilson + @"
1 37|=9,0 27.5,0 27.5,80.5 37,80.5 37,100 1,100 1,80.5 8.5,80.5 8.5,24.5 0,24.5 0,9.5
6 62|=9,0 53,0 62,9 62,27.5 43,27.5 43,19.5 19.5,19.5 19.5,39.5 52,39.5 62,49 62,91 53,100 9,100 0,91 0,9|o19.5,59 42.5,59 42.5,80.5 19.5,80.5
9 62|=9,0 53,0 62,9 62,91 53,100 9,100 0,91 0,72.5 19,72.5 19,80.5 42.5,80.5 42.5,60.5 10,60.5 0,51 0,9|o19.5,19.5 42.5,19.5 42.5,41 19.5,41";
        // the White Sox of 1986: the foot of the 7 stands further left
        const string Chicago = Sand + @"
7 65|=0,0 65,0 65,20 31,79.5 37,79.5 37,100 0,100 0,79.5 9.5,79.5 43,20 20.5,20 20.5,29.5 0,29.5";
        // Cincinnati: narrow and broad in the stroke, a slanting 2, no feet (0, 5, 7 and 8 were on no photo of these years and follow the others)
        const string Reds = @"
0 56|=9,0 47,0 56,9 56,91 47,100 9,100 0,91 0,9|o18.5,19.5 37.5,19.5 37.5,80.5 18.5,80.5
1 27.5|=11,0 27.5,0 27.5,100 6,100 6,27 0,27 0,13
2 60|=10,0 51,0 60,10 60,35.5 22,80 60,80 60,100 0,100 0,74.5 39.5,27.5 39.5,19.5 20.5,19.5 20.5,27 0,27 0,10
3 61|=11,0 52,0 61,9 61,44 56.5,49.5 61,54.5 61,90 51,100 11,100 0,89 0,73 19,73 19,80.5 41,80.5 41,58.5 22,58.5 22,39 41.5,39 41.5,18.5 19,18.5 19,26 0,26 0,11
4 65|=33,0 58,0 58,60 65,60 65,79.5 58,79.5 58,100 39,100 39,79.5 0,79.5 0,58|o39,30 39,60 19,60
5 60|=0,0 59,0 59,19.5 19,19.5 19,38 51,38 60,47 60,90 50,100 11,100 0,89 0,73 19,73 19,80.5 40.5,80.5 40.5,57.5 0,57.5
6 56|=47,100 9,100 0,91 0,10 10,0 48,0 56,9 56,25 38.5,25 38.5,19 20,19 20,40 47,40 56,49 56,91|o37.5,80 19,80 19,59 37.5,59
7 60|=0,0 60,0 60,22 29,100 8,100 40,19.5 0,19.5
8 60|=11,0 49,0 59,10 59,43.5 54.5,49.5 60,55.5 60,90 50,100 10,100 0,90 0,55.5 5,49.5 1,43.5 1,10|o19.5,19 40.5,19 40.5,40 19.5,40|o19.5,59 40.5,59 40.5,81 19.5,81
9 56|=9,0 47,0 56,9 56,90 46,100 8,100 0,91 0,75 17.5,75 17.5,81 36,81 36,60 9,60 0,51 0,9|o18.5,20 37,20 37,41 18.5,41";
        // Boston at home: broad and thin, ends cut on a slant, a curved 7 (the 0 was on no photo)
        const string Boston = @"
0 73|=14,0 59,0 73,13 73,87 59,100 14,100 0,87 0,13|o19,14.5 53.5,14.5 58,19 58,81.5 54,85.5 19,85.5 14.5,81.5 14.5,19
1 37|=11,0 28,0 28,84.5 37,84.5 37,100 0,100 0,84.5 12.5,84.5 12.5,22 2,22 2,13
2 74|=15,0 60,0 74,14 74,38 16,73.5 14.5,76 14.5,85.5 72,85.5 72,100 0,100 0,67.5 60,30.5 60,19 55,14.5 20,14.5 15,19 15,38.5 0,31 0,15
3 74|=15,0 60,0 72,13 72,43 67,49 73,55 74,87 62,100 16,100 3,87 3,72 17,63 17,80 22,85.5 55,85.5 59,80 59,61 54,56 42,56 37,51 37,46 41,41 53,41 57,37 57,19 52,14.5 21,14.5 15,20 15,40 0,37 0,15
4 70|=38,0 55,0 55,61 70,61 70,76 55,76 55,100 41,100 41,76 0,76 0,65|o41,26 41,61 18,61
5 72|=0,0 72,0 72,15.5 15,15.5 15,37 60,37 72,50 72,87 59,100 14,100 0,86 0,71 14.5,62 14.5,80 20,85 54,85 58,80 58,56 53,52 0,52
6 75|=13,0 62,0 74,12 74,23 60,31 60,20 55,14.5 20,14.5 14.5,20 14.5,46 19,42.5 63,42.5 75,55 75,87 62,100 13,100 0,87 0,13|o20,57 56,57 61,62 61,81 56,86 20,86 15,81 15,62
7 73|=0,0 73,0 73,31 62,38 53,46 44,56 37,65 29,76 24,88 21,100 5,100 8,90 15,73 23,59 33,46 43,36 58,22 58,14.5 15,14.5 15,34 0,27
8 73|=14,0 59,0 73,13 73,44 69,49.5 73,55 73,87 59,100 14,100 0,87 0,55 3.5,49.5 0,44 0,13|o19,14.5 53.5,14.5 58,19 58,38 53.5,42.5 19,42.5 14.5,38 14.5,19|o19,56 54,56 59,60.5 59,81.5 54,86 20,86 15,81.5 15,60.5
9 75|=62,100 13,100 1,88 1,77 15,69 15,80 20,85.5 55,85.5 60.5,80 60.5,54 56,57.5 12,57.5 0,45 0,13 13,0 62,0 75,13 75,87|o55,43 19,43 14,38 14,19 19,14 55,14 60,19 60,38";
        // the Cubs' own numerals: upright rectangles with round corners; a level bar and a foot on the 1, a wedge at the upright of the 5
        const string Cubs = @"
0 60.5|=0,0*22 60.5,0*22 60.5,100*22 0,100*22|o16.5,16*7 44,16*7 44,84*7 16.5,84*7
1 37.5|=0,0 27.5,0 27.5,84 37.5,84 37.5,100 0,100 0,84 11,84 11,16 0,16
2 62|=0,26.5 0,0*22 62,0*22 62,45*22 17,58*15 17,84 62,84 62,100 0,100 0,47*17 45,36*13 45,16*7 17,16*7 17,26.5
3 59|=0,28 0,0*22 59,0*22 59,44*13 52,50 59,56*13 59,100*22 0,100*22 0,71 16.5,71 16.5,84*7 43,84*7 43,58*5 18,58 18,42 43,42*5 43,16*7 16.5,16*7 16.5,28
4 57.5|=31,0 49,0 49,59 57.5,59 57.5,75 49,75 49,100 33,100 33,75 0,75 0,61|o33,31 33,59 18,59
5 62|=0,0 62,0 62,16 17,16 17,36 24,33.5* 62,33.5*22 62,100*22 0,100*22 0,66.5 16.5,66.5 16.5,84*7 46,84*7 46,50*7 23,50*6 17,55 17,60.5 0,50
6 59|=59,26.5 59,0*22 0,0*22 0,100*22 59,100*22 59,40.5*20 24,40.5*8 16.5,43.5 16.5,16*7 43,16*7 43,26.5|o16.5,56.5*7 43,56.5*7 43,84*7 16.5,84*7
7 58|=0,0 58,0 58,17 16.5,100 0,100 41,15.5 0,15.5
8 57|=0,0*22 57,0*22 57,44*13 51,50 57,56*13 57,100*22 0,100*22 0,56*13 6,50 0,44*13|o16.5,16*6 40.5,16*6 40.5,42*6 16.5,42*6|o16.5,58*6 40.5,58*6 40.5,84*6 16.5,84*6
9 59|=0,73.5 0,100*22 59,100*22 59,0*22 0,0*22 0,59.5*20 35,59.5*8 42.5,56.5 42.5,84*7 16,84*7 16,73.5|o16,16*7 42.5,16*7 42.5,43.5*7 16,43.5*7";
        // Montreal: a narrow Egyptian: broad uprights, thin level strokes, slab feet, a wave under the 2 and on the 7
        const string Expos = @"
0 55|=0,0*36 55,0*36 55,100*36 0,100*36|o16.7,11*24 38.8,11*24 38.8,89*24 16.7,89*24
1 36.5|=0,22 0,14 13,11* 17.5,0 26.5,0 26.5,91.5*4 36.5,91.5 36.5,100 0,100 0,91.5 9.8,91.5*4 9.8,22
2 53|=0,34.5 0,0* 51.7,0* 51.7,38* 22.5,63* 14.3,81.6 18,80* 31,86* 43,84* 43,67 52.7,67 51.5,100* 28,100* 14,92* 6,94* 6,100 0,100 0,89 2,69* 36.3,37* 36.3,11.4* 14,11.4* 14,34.5
3 49.5|=0,29 0,0* 48,0* 48,38* 42,46 49.5,54* 49.5,100* 0,100* 0,69 12.5,69 12.5,89* 33,89* 33,52.5* 9.5,52.5 9.5,40 33,40* 33,11* 13.5,11* 13.5,29
4 59.5|=29,0 47,0 47,65 59.5,65 59.5,76.5 47,76.5 47,91*3 56,91 56,100 21,100 21,91 31,91*3 31,76.5 0,76.5 0,65|o13.5,65 31,65 31,28
5 52|=0,0 52,0 52,14.5 15,14.5 15,38.5 21,34*5 52,34* 52,100* 0,100* 0,68 13,68 13,90* 36,90* 36,45* 14,45* 12.7,56.7 0,56.7
6 51|=49,31 49,0* 0,0*36 0,100*36 50.7,100* 50.7,39.5* 21,39.5*8 15.5,45 15.5,11.4* 34,11.4* 34,31|o16,49*22 34.7,49*22 34.7,90.5*22 16,90.5*22
7 58|=0,32 0,0* 23,0* 38,7.5* 49,5* 51,0 58,0 31,51* 25,76* 25,100 6,100 8,74* 20,48* 42,16 34,20* 19,15* 9.5,18* 9.5,32
8 51|=1,0* 50,0* 50,38* 37.5,48 51,57* 51,100* 0,100* 0,57* 13,48 1,38*|o15,12* 35.5,12* 35.5,31* 25.5,41 15,31*|o25.5,56.5 36,66* 36,88.6* 14.5,88.6* 14.5,66*
9 51|=1.7,69 1.7,100* 50.7,100*36 50.7,0*36 0,0* 0,60.5* 29.7,60.5*8 35.2,55 35.2,88.6* 16.7,88.6* 16.7,69|o34.7,51*22 16,51*22 16,9.5*22 34.7,9.5*22";
        // Houston: a block with a straight 7
        const string Houston = Athletic + @"
1 26|=15,T R,T R,B 10,B 10,24.5 L,24.5 L,16
4 61|=33.5,0 52,0 52,61 61,61 61,77.5 52,77.5 52,100 36,100 36,77.5 0,77.5 0,54|o36,28 36,61 16,61
7 60|=L,T R,T R,31 19,B L,B 43,27 43,17 L,17";
        // Seattle: the same, broader
        const string Seattle = Athletic + @"
1 27|=15.5,T R,T R,B 8,B 8,28 L,28 L,16
4 62|=35,0 54.5,0 54.5,59 62,59 62,78 54.5,78 54.5,100 35,100 35,78 0,78 0,58|o35.5,36 35.5,59 20,59
7 60|=L,T R,T R,30 23,B L,B 39,27 39,18.5 L,18.5";
        // Philadelphia: a heavy round grotesque
        const string Phillies = @"
0 63|=0,0*26 63,0*26 63,100*26 0,100*26|o20,16.5*12 43.5,16.5*12 43.5,83.5*12 20,83.5*12
1 43.5|=0,32 0,18 19,17* 24,0 43.5,0 43.5,100 21,100 21,32
2 63.7|=0,38 0,0* 63.7,0* 63.7,44* 36,68* 26,82 63.7,82 63.7,100 0,100 3,74* 44,45* 44,16* 19.7,16* 19.7,38
3 65|=0,31 0,0* 63,0* 63,38* 55.5,47 65,54* 65,100* 0,100* 0,65 20,65 20,80* 43,80* 43,56.5* 24,56.5 24,38.5 42,38.5* 42,18* 20,18* 20,31
4 68|=39.7,0 60.5,0 60.5,62 68,62 68,80.5 60.5,80.5 60.5,100 38,100 38,80.5 0,80.5 0,59.5|o38,37 38,61.5 21,61.5
5 67|=2,0 67,0 67,19 20.5,19 20.5,39 27,31* 67,31* 67,100* 0,100* 0,68 20,68 20,82* 48,82* 48,48.5* 23,48.5* 20,56 0,55
6 68.3|=67.8,28.5 67.8,0* 0,0*40 0,100*40 68.3,100* 68.3,34.5* 32,34.5* 22.5,41 22.5,18* 46,18* 46,29|o22.5,51.5* 46.8,51.5* 46.8,83* 22.5,83*
7 69|=0,0 69,0 69,17 45,47* 35.5,75* 34,100 11,100 14,72* 25,45* 45,19 0,19
8 66|=1.5,0* 64.5,0* 64.5,38* 55,47 66,55* 66,100* 0,100* 0,55* 11,47 1.5,38*|o21.8,18* 42.8,18* 42.8,40* 21.8,40*|o21.8,58* 43.2,58* 43.2,81* 21.8,81*
9 68|=0,69 0,100* 68,100*38 68,0*38 0,0* 0,66* 37,66* 47,58 47,82.5* 19.7,82.5* 19.7,69|o22,16* 47.3,16* 47.3,48* 22,48*";
        // San Diego: heavy, narrow and round, slots for holes, deep notches in 3 and 8 (the 7 was on no photo)
        const string Padres = @"
0 58|=0,0*22 58,0*22 58,100*22 0,100*22|o21,17*8 37,17*8 37,83*8 21,83*8
1 35.5|=0,14 14.5,0 35.5,0 35.5,100 14.5,100 14.5,28 0,34.5
2 57|=0,39.5 0,0*22 57,0*22 57,44*6 22,82.5 57,82 57,100 0,100 0,77*5 36,38.5*4 36,17*7 21.5,17*7 21.5,39.5
3 58|=0,33.5 0,0*22 58,0*22 58,45*13 48,49 58,53*13 58,100*22 0,100*22 0,65.5 21,65.5 21,83*7 36.5,83*7 36.5,57.5*5 18,57.5 18,40.5 36.5,40.5*5 36.5,17*7 21.5,17*7 21.5,33.5
4 57.5|=25.5,0 51,0 51,59 57.5,59 57.5,75.5 51,75.5 51,100 28.5,100 28.5,75.5 0,75.5 0,58|o28.5,29 28.5,58.5 15.5,58.5
5 57|=0,0 57,0 57,17 21,17 21,36 26,30*6 57,30*22 57,100*22 0,100*22 0,65.5 21,65.5 21,83*7 35.5,83*7 35.5,48.5*6 24,48.5*4 21.5,52 21.5,56 0,56
6 57.5|=57.5,29.5 57.5,0*22 0,0*22 0,100*22 57.5,100*22 57.5,35.5*20 29,35.5* 21.5,42 21.5,17.5*7 36,17.5*7 36,29.5|o21.5,52*7 36,52*7 36,83*7 21.5,83*7
7 57|=0,0 57,0 57,22 24,100 1.5,100 35,17 0,17
8 59|=.5,0*22 58.5,0*22 58.5,43* 48.5,47.5 59,52* 59,100*22 0,100*22 0,52* 10.5,47.5 .5,43*|o22,17*7 37.5,17*7 37.5,38.5*7 22,38.5*7|o22,57*7 37.5,57*7 37.5,83*7 22,83*7
9 57|=0,68 0,100*22 57,100*22 57,0*22 0,0*22 0,63*20 28,63* 35.5,57 35.5,83*7 21,83*7 21,68|o21.5,16.5*7 35.5,16.5*7 35.5,46.5*7 21.5,46.5*7";
        // San Francisco: very broad uprights, thinner level strokes, slots for holes (the 6 is the 9 turned round)
        const string Giants = @"
0 66|=0,0*25 66,0*25 66,100*25 0,100*25|o24.5,15*9 42,15*9 42,84.5*9 24.5,84.5*9
1 40|=0,29.5 0,11.5 13,9.5* 15,0 40,0 40,100 14.5,100 14.5,29.5
2 68|=0,32 0,0* 68,0* 68,41*28 29,81 68,81 68,100 0,100 0,79*20 43.5,42* 43.5,14* 25,14* 25,32
3 69|=0,32.5 0,0*26 69,0*26 69,43* 60.5,50 69,57* 69,100*26 0,100*26 0,66.5 24.5,66.5 24.5,84.5*9 44.5,84.5*9 44.5,57.5*6 24,57.5 24,42.5 44.5,42.5*6 44.5,15.5*9 24.5,15.5*9 24.5,32.5
4 70|=36,0 65,0 65,59 70,59 70,78 65,78 65,100 40.5,100 40.5,78 0,78 0,54|o40.5,27 40.5,58.5 19,58.5
5 68|=0,0 65.5,0 65.5,19 25,19 25,38 33,34.5* 68,34.5* 68,100* 0,100* 0,66 25,66 25,84.5*8 43,84.5*8 43,50*9 28,50*8 25.5,54.5 0,54.5
6 70.5|=70.5,34.5 70.5,0*26 0,0*28 0,100*28 70.5,100*28 70.5,39* 37.5,39* 27.5,42 27.5,15* 45,15* 45,34.5|o27.5,54.5* 43.5,54.5* 43.5,85* 27.5,85*
7 69|=0,0 69,0 69,23.5 36.5,72*22 32.5,100 5.5,100 7,75*25 44,18.5 0,18.5
8 70|=1,0*26 69,0*26 69,42* 61.5,49 70,56* 70,100*26 0,100*26 0,56* 8.5,49 1,42*|o25,15.5*9 44,15.5*9 44,41*9 25,41*9|o25,57*9 44,57*9 44,84.5*9 25,84.5*9
9 70.5|=0,65.5 0,100*26 70.5,100*28 70.5,0*28 0,0*28 0,61* 33,61* 43,58 43,85* 25.5,85* 25.5,65.5|o27,15* 43,15* 43,45.5* 27,45.5*";
        // Toronto: a line of the other colour runs along the middle of every stroke
        const string Jays = @"
0 67|#l,t* r,t* r,b* l,b*
1 34|=0,0 34,0*10 34,100 10.5,100 10.5,25 0,25|i0,13 22.5,13*3 22.5,100
2 63.5|=0,0 63.5,0*28 63.5,44*20 24,78.5 63.5,78.5 63.5,100 0,100 0,73*8 42,37*8 42,23*11 0,23|i0,11.5 53,11.5*20 53,39*16 11.5,77*6 11.5,89.5 63.5,89.5
3 61|=0,0 60.5,0*28 60.5,48*20 49,53.5 61,58*20 61,100*28 0,100 0,79 38,79*8 38,62*8 0,62 0,42 38,42*8 38,25*8 0,25|i0,13.3 49.3,13.3*22 49.3,53*22 0,53|i30,53 49.5,53*22 49.5,89.7*22 0,89.7
4 73.5|=0,83*8 41,83 41,100 65.5,100 65,83 73.5,83 73.5,60 64,60 62.5,0*14 40,0*13 0,66*8|o39.5,38 39.5,60.5 25.5,60.5|i73.5,71.3 7,73*3 48,3*3.5 51,8*2 53.5,100
5 61|59,t l,t l,45 r,45* r,b* L,b
6 75|=0,30* 75,30* 75,100* 0,100*|o23,51.5* 51.5,51.5* 51.5,78* 23,78*|=39,0 65.5,0 38,44 14,60 3,54|i#10.5,39* 63.5,39* 63.5,90.5* 10.5,90.5*|i~52,0 15,53
7 61|=0,0 58,0*16 62.5,20*12 30,100 4.6,100 37.5,22.7 0,22.7|i~0,11 52,11*8 17.5,100
8 67|=1,0*32 66,0*32 66,46* 58,50 67,54* 67,100*32 0,100*32 0,54* 9,50 1,46*|o24,23* 43,23* 43,39* 24,39*|o23,62* 44.5,62* 44.5,77.5* 23,77.5*|i#12,11.5* 55,11.5* 55,50* 12,50*|i#11,50* 56.5,50* 56.5,90* 11,90*
9 73|=0,0* 73,0* 73,70* 0,70*|o24,21* 51,21* 51,49* 24,49*|=14.5,100 40.5,100 71.5,46 60,40 36,57|i#11,11* 62.5,11* 62.5,62* 11,62*|i~28,100 59.5,47";

        // Names: plain block capitals, the A a sharp trapezoid. The small letters are the raised ones of McDOWELL and other real names.
        const string Letters = @"
A 62|^l-.5,B c,T*17 r+.5,B|l+6,68 r-6,68
B 62|#l,t r,t* r,49* l,49|#l,49 r,49* r,b* l,b
C 60|r,t+24 r,t* l,t* l,b* r,b* r,b-24
D 62|#l,t r,t* r,b* l,b
E 56|R,t l,t l,b R,b|l,49 R-8,49
F 55|R,t l,t l,B|l,50 R-8,50
G 62|r,t+23 r,t* l,t* l,b* r,b* r,54 c+1,54
H 62|l,T l,B|r,T r,B|l,m r,m
I 0|c,T c,B
J 57|r,T r,b* l,b* l,b-27
K 62|=L,T n,T n,43 h-1,T R,T c+5,46 R+1,B h,B n+3,66 n,71 n,B L,B
L 54|l,T l,b R,b
M 74|^l,B l,T c,B*5 r,T r,B
N 63|^l,B l,T r,B r,T
O 62|#l,t* r,t* r,b* l,b*
P 60|l,B l,t r,t* r,56* l,56
Q 62|#l,t* r,t* r,b* l,b*|/c+3,62 r+4,B+4
R 62|l,B l,t r,t* r,52* l,52|c-2,52 r,55* r,B
S 60|r,t+22 r,t* l,t* l,49* r,49* r,b* l,b* l,b-22
T 58|L,t R,t|c,T c,B
U 62|l,T l,b* r,b* r,T
V 61|^l,T c,B*8 r,T
W 82|^l,T l+15,B*7 c,15*4 r-15,B*7 r,T
X 64|/l+1,T r-1,B|/r-1,T l+1,B
Y 61|=L,T n+1,T c,32 h-1,T R,T q,57 q,B p,B p,57
Z 58|L,t R,t|/r-2,t l+2,b|L,b R,b
Ñ 63|^l,B l,T r,B r,T|=c-15,-6 c-15,-12 c-8,-18 c+7,-13 c+15,-18 c+15,-12 c+8,-6 c-7,-11
' 0|=p,T q,T q-3,31 p+3,31
- 34|L,53 R,53
. 0|=p,B p,82 q,82 q,B
c 46|r,t+19 r,t* l,t* l,64* r,64* r,53
e 48|l,64 r,64 r,41* l,41* l,b* r,b* r,b-8
a 47|l,42 l,38* r,38* r,B|r,64 l,64* l,b* r,b
i 0|c,34 c,B|=p,24 p,8 q,8 q,24";

        static Dictionary<char, string> Read(string s)
        {
            Dictionary<char, string> d = new Dictionary<char, string>(); foreach (string q in s.Split('\n')) { string t = q.Trim(); if (t.Length > 2) d[t[0]] = t.Substring(2); } return d;       // a later line takes the place of an earlier one
        }
        static Face Make(string signs, double s, double h, double k, double w, double gap, bool round) { Face f = new Face(); f.Signs = Read(signs); f.S = s; f.H = h; f.K = k; f.W = w; f.Gap = gap; f.Round = round; return f; }
        static readonly Dictionary<string, Face> faces = new Dictionary<string, Face>();
        /// <summary>A face by its name in the table of the clubs: "wilson", "athletic/16.5" with the breadth of its strokes, or the five to six words of a face for names: S H K W Gap, round.</summary>
        static Face Of(string name)
        {
            lock (faces)
            {
                Face f; if (faces.TryGetValue(name, out f)) return f; string[] q = name.Split('/', ' '); double s = q.Length > 1 ? Num(q[1]) : 16; switch (q[0])
                {
                    case "athletic": f = Make(Athletic, s, s, 12, 1, 0, false); break; case "kansas": f = Make(Kansas, s, s, 10, 1, 0, false); break; case "chicago": f = Make(Chicago, 19, 19.5, 0, 1, 0, false); break; case "sand": f = Make(Sand, 19, 19.5, 0, 1, 0, false); break; case "footed": f = Make(Footed, s, s, 12, 1, 0, false); break; case "heavy": f = Make(Heavy, 19.6, 19.3, 9, 1.14, 0, false); break;
                    case "houston": f = Make(Houston, 16, 16.5, 11, 1, 0, false); break; case "seattle": f = Make(Seattle, 19.5, 18.5, 11.5, 1, 0, false); break; case "jays": f = Make(Jays, 23.5, 23, 22, 1, 0, true); f.Inlay = true; break;
                    case "wilson": f = Make(Wilson, 19, 19.5, 0, 1, 0, false); break; case "reds": f = Make(Reds, 19, 19.5, 0, 1, 0, false); break; case "boston": f = Make(Boston, 15, 15, 0, 1, 0, false); break;
                    case "cubs": f = Make(Cubs, 16, 16, 0, 1, 0, true); break; case "expos": f = Make(Expos, 16, 11, 0, 1, 0, true); break; case "phillies": f = Make(Phillies, 20, 17, 0, 1, 0, true); break; case "padres": f = Make(Padres, 21, 17, 0, 1, 0, true); break; case "giants": f = Make(Giants, 24, 15.5, 0, 1, 0, true); break;
                    default: f = Make(Letters, Num(q[0]), Num(q[1]), Num(q[2]), Num(q[3]), Num(q[4]), q.Length > 5); break;
                }
                faces[name] = f; return f;
            }
        }

        // ------------------------------------------------------------------ from strokes to outlines

        static double Num(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
        static double At(string s, double w, Face f, bool x)
        {
            double v, a = (x ? f.S : f.H) / 2; switch (s[0])
            {
                case 'L': case 'T': v = 0; break; case 'l': case 't': v = a; break; case 'c': v = w / 2; break; case 'm': v = 50; break; case 'n': v = a * 2; break; case 'r': v = w - a; break; case 'b': v = 100 - a; break; case 'R': v = w; break; case 'B': v = 100; break; case 'p': v = w / 2 - a; break; case 'q': v = w / 2 + a; break; case 'h': v = w - a * 2; break;
                default: return Num(s) * (x ? f.W : 1);
            }
            return s.Length > 1 ? v + Num(s.Substring(1)) * (x ? f.W : 1) : v;
        }
        /// <summary>The outlines of one letter; solid parts run one way round and holes the other, so that parts lying over each other become one. thin: only a line of this breadth along the middle of the strokes.</summary>
        static double Draw(char ch, Face f, List<PointF[]> to, double thin)
        {
            string s; if (!f.Signs.TryGetValue(ch, out s)) return 0; string[] part = s.Split('|'); double w = Num(part[0]) * f.W; if (w <= 0) w = f.S; for (int i = 1; i < part.Length; i++)
            {
                string t = part[i]; if (t[0] == 'i') { if (thin <= 0) continue; t = t.Substring(1); } char kind = t[0]; if ("#/=o~^".IndexOf(kind) >= 0) t = t.Substring(1); else kind = ' '; bool ring = kind == '=' || kind == 'o'; if (ring && thin > 0) continue; List<double[]> p = new List<double[]>();
                foreach (string e in t.Split(' ')) { int star = e.IndexOf('*'); string[] a = (star < 0 ? e : e.Substring(0, star)).Split(','); p.Add(new double[] { At(a[0], w, f, true), At(a[1], w, f, false), star < 0 ? 0 : star < e.Length - 1 ? Num(e.Substring(star + 1)) : ring ? 999 : f.K }); }
                if (ring) { p = Bend(p, true, f.Round); PointF[] o = new PointF[p.Count]; for (int k = 0; k < o.Length; k++) o[k] = P(p[k][0], p[k][1]); Ring(to, o, kind == 'o'); continue; }
                if (kind == '^') { Zigzag(to, p, f.W, thin > 0 ? thin : f.S, thin > 0 ? thin : f.H); continue; }
                if (kind == '/') { double dx = p[1][0] - p[0][0], dy = p[1][1] - p[0][1], b = (thin > 0 ? thin : (f.S * .6 + f.H * .4)) / 2 * Math.Sqrt(dx * dx + dy * dy) / Math.Abs(dy); Ring(to, new PointF[] { P(p[0][0] - b, p[0][1]), P(p[0][0] + b, p[0][1]), P(p[1][0] + b, p[1][1]), P(p[1][0] - b, p[1][1]) }, false); continue; }
                Stroke(to, Bend(p, kind == '#', f.Round), kind == '#', thin > 0 ? thin : f.S, thin > 0 ? thin : f.H, kind == '~');
            }
            return w;
        }
        static PointF P(double x, double y) { return new PointF((float)x, (float)y); }
        static void Ring(List<PointF[]> to, PointF[] p, bool hole) { double a = 0; for (int i = 0; i < p.Length; i++) { PointF q = p[i], r = p[(i + 1) % p.Length]; a += (double)q.X * r.Y - (double)r.X * q.Y; } if (a < 0 != hole) Array.Reverse(p); to.Add(p); }
        /// <summary>Puts the cut or the quarter of a round in the place of every soft corner. Two soft corners share the line between them.</summary>
        static List<double[]> Bend(List<double[]> p, bool closed, bool round)
        {
            List<double[]> r = new List<double[]>(); int n = p.Count; for (int i = 0; i < n; i++)
            {
                double[] b = p[i]; if (b[2] == 0 || !closed && (i == 0 || i == n - 1)) { r.Add(b); continue; } double[] a = p[(i + n - 1) % n], c = p[(i + 1) % n]; double la = Far(a, b), lc = Far(c, b), ka = Math.Min(b[2], Share(a, b, la, closed || i > 1)), kc = Math.Min(b[2], Share(c, b, lc, closed || i < n - 2)), ax = b[0] + (a[0] - b[0]) * ka / la, ay = b[1] + (a[1] - b[1]) * ka / la, cx = b[0] + (c[0] - b[0]) * kc / lc, cy = b[1] + (c[1] - b[1]) * kc / lc;
                if (!round) { r.Add(new double[] { ax, ay }); r.Add(new double[] { cx, cy }); continue; }
                for (int j = 0; j <= 14; j++) { double u = j / 14.0 * Math.PI / 2, s = Math.Pow(Math.Sin(u), .94), t = Math.Pow(Math.Cos(u), .94); r.Add(new double[] { b[0] + (ax - b[0]) * (1 - s) + (cx - b[0]) * (1 - t), b[1] + (ay - b[1]) * (1 - s) + (cy - b[1]) * (1 - t) }); }
            }
            return r;
        }
        static double Share(double[] a, double[] b, double l, bool soft) { return a[2] <= 0 || !soft ? l * .95 : a[2] < l / 2 ? l - a[2] : l * .5; }
        static double Far(double[] a, double[] b) { return Math.Max(1e-6, Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]))); }
        /// <summary>A line of cloth, s broad where it stands upright and h where it lies; level: a slanting end is cut level, not square.</summary>
        static void Stroke(List<PointF[]> to, List<double[]> p, bool closed, double s, double h, bool level)
        {
            double k = s / h; for (int i = p.Count - 1; i > 0; i--) if (Far(p[i], p[i - 1]) < .01) p.RemoveAt(i); if (closed && Far(p[0], p[p.Count - 1]) < .01) p.RemoveAt(p.Count - 1); int n = p.Count; if (n < 2) return; PointF[] a = new PointF[n], b = new PointF[n]; for (int i = 0; i < n; i++)
            {
                double[] o = p[i], q = closed || i > 0 ? p[(i + n - 1) % n] : null, r = closed || i < n - 1 ? p[(i + 1) % n] : null; double ux = 0, uy = 0, vx = 0, vy = 0; if (q != null) Way(q, o, k, out ux, out uy); if (r != null) Way(o, r, k, out vx, out vy); if (q == null) { ux = vx; uy = vy; } if (r == null) { vx = ux; vy = uy; }
                double nx = -(uy + vy), ny = ux + vx, l = Math.Sqrt(nx * nx + ny * ny); nx /= l; ny /= l; double c = Math.Max(.4, nx * -uy + ny * ux), d = s / 2 / c; a[i] = P(o[0] + nx * d, o[1] + ny * d / k); b[i] = P(o[0] - nx * d, o[1] - ny * d / k);
                if (level && (q == null || r == null) && Math.Abs(uy) > .5) { double e = d / Math.Abs(uy) * Math.Sign(nx); a[i] = P(o[0] + e, o[1]); b[i] = P(o[0] - e, o[1]); }
            }
            if (closed) { double x = 0, y = 0; for (int i = 0; i < n; i++) { PointF q = a[i], r = a[(i + 1) % n]; x += (double)q.X * r.Y - (double)r.X * q.Y; q = b[i]; r = b[(i + 1) % n]; y += (double)q.X * r.Y - (double)r.X * q.Y; } bool first = Math.Abs(x) > Math.Abs(y); Ring(to, a, !first); Ring(to, b, first); return; }
            PointF[] all = new PointF[n * 2]; for (int i = 0; i < n; i++) { all[i] = a[i]; all[n * 2 - 1 - i] = b[i]; } Ring(to, all, false);
        }
        /// <summary>Slanting and upright bars that go up and down in turn, as in A, M, N, V and W, in one outline with level ends; a third number at a turn: half the breadth of its flat end.</summary>
        static void Zigzag(List<PointF[]> to, List<double[]> p, double wide, double s, double h)
        {
            int n = p.Count; double[] a = new double[n], b = new double[n], w = new double[n]; for (int i = 0; i < n - 1; i++) { double dx = p[i + 1][0] - p[i][0], dy = p[i + 1][1] - p[i][1]; w[i] = Math.Abs(dx) < 1 ? s / 2 : (s * .6 + h * .4) / 2 * Math.Sqrt(dx * dx + dy * dy) / Math.Abs(dy); }
            for (int i = 0; i < n - 1; i++)
            {
                a[i] = p[i][0] + (p[i][2] > 0 ? (i > 0 ? Math.Min(p[i][2] * wide, (w[i - 1] + w[i]) * .85) : p[i][2] * wide) - w[i] : 0); b[i] = p[i + 1][0] - (p[i + 1][2] > 0 ? (i < n - 2 ? Math.Min(p[i + 1][2] * wide, (w[i] + w[i + 1]) * .85) : p[i + 1][2] * wide) - w[i] : 0);
            }
            List<PointF> up = new List<PointF>(), low = new List<PointF>(); for (int i = 0; i < n; i++)
            {
                double y = p[i][1], left = i > 0 ? b[i - 1] - w[i - 1] : a[0] - w[0], right = i < n - 1 ? a[i] + w[i] : b[i - 1] + w[i - 1]; bool top = i < n - 1 ? y < p[i + 1][1] : y < p[i - 1][1]; List<PointF> flat = top ? up : low; flat.Add(P(left, y)); flat.Add(P(right, y)); if (i == 0 || i == n - 1) continue;
                double z = p[i - 1][1], l = (b[i - 1] - a[i - 1]) / (y - z), r = (b[i] - a[i]) / (p[i + 1][1] - y), at = z + (a[i] - w[i] - r * (y - z) - a[i - 1] - w[i - 1]) / (l - r); (top ? low : up).Add(P(a[i - 1] + w[i - 1] + l * (at - z), at));       // the inside of the turn: the right side of the bar before meets the left side of the bar behind
            }
            low.Reverse(); up.AddRange(low); Ring(to, up.ToArray(), false);
        }
        static void Way(double[] a, double[] b, double k, out double x, out double y) { x = b[0] - a[0]; y = (b[1] - a[1]) * k; double l = Math.Sqrt(x * x + y * y); x /= l; y /= l; }

        // ------------------------------------------------------------------ the clubs

        /// <summary>
        /// What a club sewed on in one year at home or on the road. Number, Name: the faces; NumInk, NameInk: fill, edge, second edge (-1 none); NumEdge, Second, NameEdge: how broad the edges are; Gap: between two digits; NameHigh, Radius, Above: how high the letters are, the radius of the arch through their middle, and how far this middle
        /// lies over the top of the number at the back's middle, all of them in hundredths of the number's height. Wide: a longer name is made narrower. Arch: r the letters stand like a fan on the arch, v they stand upright and are cut to it. Named: was there a name at all?
        /// </summary>
        public sealed class Style { public string Number, Name, Club; public int[] NameInk, NumInk; public char Arch; public bool Named; public double NumEdge, Second, NameEdge, Gap, NameHigh, Radius, Above, Wide; }

        // club and its shirts (86h: home 1986) | number: face, gap, edge, second edge | name: S H K W Gap of its letters (round) | height, radius, middle over the number, edge, widest | arch, + names worn or - not | colours of the name: fill/edge | of the number: fill/edge/second edge
        // Six digits in the place of a shirt: only when the shirt has this colour. Baltimore's orange pullover had black letters, Oakland's gold one green letters with a white edge on the number; both are the colours that the cartridge's shirts have here.
        // Every line was measured on photos of shirts of that club and that year (mlbcollectors.com and others), a few on the years next to it. Clubs without names have a line for them all the same, never worn.
        const string Clubs = @"
ATL 86h|wilson 19 2.5 1.1|14.5 13.5 7 .82 11|37 190 37 0 220|v+|1f4e9e|1f4e9e/ffffff/ce1141
ATL 86r|wilson 20 3.5|14.5 13.5 7 .80 9|38 185 44 0 220|v+|1f4e9e|1f4e9e/ffffff
ATL 87h|wilson 19 2.9|14.5 13.5 7 .82 17|38 200 44 0 220|v+|0c2340|d01f2f/0c2340
ATL 87r|wilson 19 2.9|14.5 13.5 7 .82 18|38 180 45 0 220|r+|0c2340|d01f2f/0c2340
BAL 86h 86r|athletic/16 19 3.3|17 16 8 .87 23|34 124 60 2 220|r+|df4601/000000|df4601/000000
BAL 87h 87r|athletic/16 18 3.3|17 16 8 .90 40|34 110 53 2 220|r+|df4601/000000|df4601/000000
BAL FA9E00|footed/16 25 3.8|17 16 8 .90 28|34 105 51 0 220|r+|000000|000000/ffffff
BOS 86h 87h|boston 16 3.3|16 15 7 .84 20|38 150 46 2 220|r-|b0202a/0c2340|b0202a/0c2340
BOS 86r 87r|wilson 13.5 0|16 15 7 .84 20|38 150 46 0 220|r-|0c2340|0c2340
CAL 86h 86r|wilson 24 2.5|16 15 7 .85 17|37 240 43 2 220|r+|b5182a/0c2340|b5182a/0c2340
CAL 87h 87r|wilson 12 2.5|15.5 14.5 7 .76 17|40 110 42 2 220|r+|b5182a/0c2340|b5182a/0c2340
CHA 86h 86r|chicago 14 0|14 13 7 .71 13|36 92 53 0 220|r+|0a1f44|0a1f44
CHA 87h 87r|athletic/16 24 3.4|14 13 7 .76 9|37 95 53 0 220|r-|0a1f44|0a1f44/c6011f
CHN 86h 87h|cubs 15.5 0|15 13 5 .80 20|37 200 46 0 220|r-|0e3386|0e3386
CHN 86r|cubs 15.5 2.8|14.5 12.5 5 .80 18|37 185 46 2.1 220|v+|cb1c29/ffffff|cb1c29/ffffff
CHN 87r|cubs 15.5 2.8|15 13 5 .80 24|37 170 47 2.1 220|r+|cb1c29/ffffff|cb1c29/ffffff
CIN 86h 87h|reds 11 1.8|17.5 17 7 .78 25|50 115 52 1 230|r+|c6011f/ffffff|c6011f/ffffff
CIN 86r|reds 12 0|17.5 17 6 .75 11|46 150 53 0 230|r+|c6011f|c6011f
CIN 87r|reds 12 0|17.5 17 6 .77 16|49 170 47 0 230|r+|c6011f|c6011f
CLE 86h 87h|athletic/16 14 3|13.5 12.5 7 .62 22|42 145 46 2.3 220|r+|0c2340/e31937|0c2340/e31937
CLE 86r|wilson 19 3|13.5 12.5 7 .66 18|44 190 50 2.6 220|v+|0c2340/e31937|0c2340/e31937
CLE 87r|wilson 15 3|13.5 12.5 7 .66 18|42 125 52 2.6 220|r+|0c2340/e31937|0c2340/e31937
DET 86h|wilson 20 0|18 17.5 7 .76 23|50 155 49 0 250|r+|0c2340|0c2340
DET 87h|wilson 24 0|18 17.5 7 .82 27|45 185 47 0 250|r+|0c2340|0c2340
DET 86r 87r|wilson 20 2|18.5 17.5 7 .78 19|56 145 50 0 250|r+|0c2340|0c2340/fa4616
HOU 86h 86r 87h 87r|houston 18 3.7|17.5 14.5 6 .81 22|39 190 48 0 220|r+|121d38|121d38/ffffff
KCA 86h|sand 18 0|18 17 7 .88 16|38 200 38 0 170|v+|0d448a|0d448a
KCA 86r|sand 18 0|18.5 17 7 .90 12|38 180 38 0 170|v+|ffffff|ffffff
KCA 87h|kansas/19.5 10 0|16.5 15.5 7 .76 14|34 130 40 0 165|v+|0d448a|0d448a
KCA 87r|kansas/19.5 18 0|19 17.5 7 .88 13|36 130 41 0 180|r+|ffffff|ffffff
LAN 86h 86r 87h 87r|athletic/15.8 16 3|15.5 14.5 7 .77 36|37 120 50 2.6 220|r+|18307c/ffffff|18307c/ffffff
MIL 86h 86r|sand 21 3.8|16 15 7 .84 20|38 150 46 2 220|r-|1546a8/ffc72c|1546a8/ffc72c
MIL 87h 87r|footed/14.6 21 3.7|16 15 7 .84 20|38 150 46 2 220|r-|26338a/ffc72c|26338a/ffc72c
MIN 86h|wilson 16 2.6|11.5 10 6 .70 16|58 250 60 0 210|v-|c9202f|c9202f/002b5c
MIN 86r|wilson 16 2.8|11.5 10 6 .70 16|58 250 60 0 210|v+|c9202f|c9202f/002b5c
MIN 87h|footed/15.5 16 3.5|15 14 7 .85 11|41 200 46 0 210|r-|002b5c|c9202f/002b5c
MIN 87r|footed/15.5 16 3.5|15 14 7 .85 11|41 200 46 0 210|r+|002b5c|c9202f/002b5c
MON 86h 87h|expos 17.5 0|18.5 16 5 .82 16|36 165 37 0 220|r+|1a3180|1a3180
MON 86r 87r|expos 17.5 0|18.5 16 5 .82 16|36 165 36 0 220|r+|c8242b|c8242b
NYA 86h 87h|wilson 19 0|16 15 7 .84 20|38 150 46 0 220|r-|0c2340|0c2340
NYA 86r 87r|wilson 19 2.6|16 15 7 .84 20|38 150 46 2 220|r-|0c2340/ffffff|0c2340/ffffff
NYN 86h 86r|athletic/15.5 18.5 2.7|12.5 11 7 .64 11|43 195 44 2 220|r+|002d72/ff5910|002d72/ff5910
NYN 87h 87r|athletic/15.5 18.5 3.3|14 13 7 .78 13|40 145 43 2 220|r+|002d72/ff5910|002d72/ff5910
OAK 86h|athletic/16.5 16.5 3.4|15 14 6 .78 8|41 450 38 0 220|r+|003831|003831/efb21e
OAK 86r|athletic/16.5 16.5 3.4|15.5 14.5 5 .77 6|41 450 40 0 220|r+|ffffff|ffffff/efb21e
OAK 87h 87r|athletic/16 16.5 3.4|16 14.5 7 .86 10|41 165 48 0 220|r+|003831|003831/efb21e
OAK FA9E00|athletic/16.5 16.5 3.4|15 14 6 .80 12|41 450 38 0 220|r+|003831|003831/ffffff
PHI 86h|phillies 4 0|12.5 11 7 .73 14|41 210 41 0 220|v+|7b1c33|7b1c33
PHI 86r|phillies 6 2.5|12.5 11 7 .73 14|41 210 41 1.6 220|v+|7b1c33/ffffff|7b1c33/ffffff
PHI 87h|phillies 4 0|14 12.5 7 .69 13|42 185 46 0 220|r+|7b1c33|7b1c33
PHI 87r|phillies 9 2.5|13.5 12.5 7 .66 10|42 185 46 1.6 220|r+|7b1c33/ffffff|7b1c33/ffffff
PIT 86h 87h|athletic/14.6 18.5 3|13.3 12.5 6 .69 16|38 165 47 1.8 220|r+|000000/fdb827|000000/fdb827
PIT 86r 87r|heavy 18.5 2.5|13.5 12.5 6 .69 16|39 140 52 1.8 220|r+|000000/fdb827|000000/fdb827
SDN 86h 86r 87h 87r|padres 17 2.9|21 15.5 14 .86 24 round|36 175 41 2.8 220|r+|3e2312/f26522|3e2312/f26522
SEA 86h|seattle 20 3 2.2|13 11 6 .62 11|41 150 47 0 220|r+|173a8a|173a8a/ffc72c/173a8a
SEA 86r|seattle 20 3 2.2|13 11 6 .60 9|41 165 57 0 220|r+|173a8a|173a8a/ffc72c/173a8a
SEA 87h 87r|seattle 20 0|14.5 12.5 6 .66 14|41 165 45 0 220|r+|173a8a|173a8a
SFN 86h 86r|giants 17 2.7|18 15.5 5 .88 9|40 185 46 2.4 220|v+|000000/fd5a1e|000000/fd5a1e
SFN 87h 87r|giants 17 2.7|18.5 15.5 5 .87 14|40 195 45 2.4 220|v+|000000/fd5a1e|000000/fd5a1e
SLN 86h 86r|athletic/16 18 2.3|15.5 14.5 8 .87 34|33.5 118 48 1.8 220|r+|b41f2e/0c2340|b41f2e/0c2340
SLN 87h 87r|athletic/16 18 2.1|15.5 14.5 8 .87 34|33.5 112 47 1.8 220|r+|b41f2e/0c2340|b41f2e/0c2340
TEX 86h|athletic/16 20 4|15 14 7 .84 18|35 240 42 0 220|r+|003278|003278/c0111f
TEX 86r|athletic/16 20 2.3|15 14 7 .89 18|39 180 47 2.3 220|r+|003278/ffffff|003278/ffffff
TEX 87h|athletic/16 20 3.6|12.5 11.5 7 .66 15|43 145 52 0 220|r+|003278|003278/c0111f
TEX 87r|athletic/16 20 3.5|12.5 11.5 7 .66 17|44 150 53 2.3 220|r+|003278/ffffff|003278/ffffff
TOR 86h 87h|jays 15 3.7|15 14.5 5 .77 25|38 210 40 0 220|r+|1a3f88|1a3f88/ffffff
TOR 86r 87r|jays 15 2.9|15 14.5 5 .77 25|38 210 40 0 220|r-|ffffff|ffffff/1a3f88";

        /// <summary>How this club wore its backs, home or road. A club that is not in the table (an all-star side): plain block in the cap's colour.</summary>
        public static Style Find(string club, bool road, int year, int cap, int shirt)
        {
            if (shirt == 0x53AEFF && (club == "KCA" || club == "MON" || club == "PHI")) road = true;       // they wear powder blue here at home too: that was their road shirt, so it carries the letters of the road
            string y = year >= 1987 ? "87" : "86"; Style s = Line(club, shirt.ToString("X6")) ?? Line(club, y + (road ? "r" : "h")), o = Line(club, y + (road ? "h" : "r")); if (s != null) { if (!Clear(s.NameInk, shirt, false) && Clear(o.NameInk, shirt, false)) { s.NameInk = o.NameInk; s.NameEdge = o.NameEdge; } if (!Clear(s.NumInk, shirt, Of(s.Number).Inlay) && Clear(o.NumInk, shirt, Of(s.Number).Inlay)) { s.NumInk = o.NumInk; s.NumEdge = o.NumEdge; s.Second = o.Second; } return s; }       // the letters of the club's other shirt (home for road) come before any colour that it never wore: Kansas City's white letters turn blue on a white shirt
            s = Line("NYA", "86r"); s.Club = club; s.NameInk = new int[] { cap, -1, -1 }; s.NumInk = new int[] { cap, 0xFFFFFF, -1 }; s.Named = true; return s;
        }
        static Style Line(string club, string shirt)
        {
            foreach (string q in Clubs.Split('\n')) if (q.StartsWith(club + " ", StringComparison.Ordinal))
                {
                    string[] f = q.Trim().Split('|'), n = f[1].Split(' '), m = f[3].Split(' '); if (Array.IndexOf(f[0].Split(' '), shirt) < 0) continue; Style s = new Style(); s.Club = club; s.Number = n[0]; s.Gap = Num(n[1]); s.NumEdge = Num(n[2]); s.Second = n.Length > 3 ? Num(n[3]) : 0; s.Name = f[2];
                    s.NameHigh = Num(m[0]); s.Radius = Num(m[1]); s.Above = Num(m[2]); s.NameEdge = Num(m[3]); s.Wide = Num(m[4]); s.Arch = f[4][0]; s.Named = f[4][1] == '+'; s.NameInk = Ink(f[5]); s.NumInk = Ink(f[6]); return s;
                }
            return null;
        }
        /// <summary>Can this be read on the shirt? line: the second colour is no edge but runs inside.</summary>
        static bool Clear(int[] i, int shirt, bool line) { return Apart(i[0], shirt) >= Near || !line && i[1] >= 0 && Apart(i[1], shirt) >= Edge && Apart(i[1], i[0]) >= .4; }
        static int[] Ink(string s) { string[] q = s.Split('/'); int[] r = { -1, -1, -1 }; for (int i = 0; i < q.Length; i++) r[i] = int.Parse(q[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture); return r; }

        // ------------------------------------------------------------------ to be read on every shirt

        /// <summary>How far apart two colours are for the eye, 0..1 and a little more: mostly light against dark.</summary>
        public static double Apart(int a, int b)
        {
            double la = Light(a), lb = Light(b), r = ((a >> 16 & 255) - (b >> 16 & 255)) / 255.0, g = ((a >> 8 & 255) - (b >> 8 & 255)) / 255.0, l = ((a & 255) - (b & 255)) / 255.0; return Math.Abs(la - lb) + .28 * Math.Sqrt(r * r + g * g + l * l);
        }
        static double Light(int c) { return Math.Pow(.2126 * Lin(c >> 16) + .7152 * Lin(c >> 8) + .0722 * Lin(c), 1 / 2.4); }
        static double Lin(int v) { return Math.Pow((v & 255) / 255.0, 2.2); }
        const double Near = .51, Edge = .46;       // a fill that is closer to the shirt needs an edge; an edge that is closer does not help
        /// <summary>
        /// The shirts of this game have the cartridge's colours, not always those of the real shirt. The real ink stays when it can be read on this one; when it is close, a white or dark edge helps it;
        /// when it is lost, the club's other colour takes its place and the first one becomes the edge.
        /// </summary>
        public static int[] Readable(int[] ink, int shirt)
        {
            int f = ink[0], a = ink[1], b = ink[2]; const double lost = .20, strong = .55; if (Apart(f, shirt) < lost)
            {
                if (a >= 0 && Apart(a, shirt) >= strong) { int t = f; f = a; a = Apart(t, shirt) >= .12 && Apart(t, f) >= lost ? t : -1; }
                else { int t = f; bool pale = Light(shirt) > .55; f = pale ? 0x14181F : 0xFFFFFF; a = Apart(t, shirt) >= .12 ? t : a >= 0 && Apart(a, f) > lost ? a : -1; } b = -1;
            }
            if (Apart(f, shirt) < Near && (a < 0 || Apart(a, shirt) < Edge || Apart(a, f) < lost)) { a = Apart(0xFFFFFF, shirt) + .1 > Apart(0x10131A, shirt) && Apart(0xFFFFFF, f) > lost ? 0xFFFFFF : 0x10131A; b = -1; }
            return new int[] { f, a, b };
        }


        // ------------------------------------------------------------------ on the back

        /// <summary>The piece of the back that is painted, in feet of the modelling pose: half its width, its lower and its upper edge.</summary>
        public const double Half = 1.28, Low = 2.27, High = 3.99;
        const double Foot = 2.365, Roof = 3.965, Tall = .97, Reach = 1.10;       // between belt and collar: where the number may begin and the name must end; the tallest number; half the width that a name may take between the sleeves

        /// <summary>A name as it is sewn on: capitals, with the small letter of McDOWELL and LaCOSS.</summary>
        public static string Capitals(string last)
        {
            string s = last.Trim(); int small = -1; for (int i = 1; i < s.Length - 1; i++) if (char.IsLower(s[i]) && char.IsUpper(s[i + 1]) && i < 3) small = i;       // the letter in front of a capital inside the name
            string u = s.ToUpperInvariant(); if (small == 1 && "cei a".IndexOf(s[1]) >= 0) u = u.Substring(0, 1) + s[1] + u.Substring(2);
            string r = ""; foreach (char q in u) r += q == 'É' || q == 'È' ? 'E' : q == 'Á' ? 'A' : q == 'Í' ? 'I' : q == 'Ó' ? 'O' : q == 'Ú' ? 'U' : q == '\u2019' ? '\'' : q; return r;
        }
        /// <summary>Letters side by side: the outlines of each from its own left edge, that edge and the width.</summary>
        sealed class Letter { public readonly List<PointF[]> Ring = new List<PointF[]>(); public double X, W; }
        static List<Letter> Row(string s, Face f, double thin, double gap, out double wide)
        {
            List<Letter> all = new List<Letter>(); double x = 0; for (int i = 0; i < s.Length; i++) { Letter one = new Letter(); one.W = s[i] == ' ' ? 50 - gap * 2 : Draw(s[i], f, one.Ring, thin); if (i > 0) x += s[i] == '.' ? gap * .4 : gap - Close(s[i - 1], s[i]) * f.W; one.X = x; all.Add(one); x += one.W; } wide = x; return all;
        }
        static double Close(char a, char b) { string p = a.ToString() + b; return p == "LT" || p == "LY" || p == "LV" ? 15 : p == "AY" || p == "AV" || p == "AT" || p == "YA" || p == "VA" || p == "TA" || p == "FA" || p == "PA" ? 5 : a == '\'' || b == '\'' ? 3 : p == "TT" || p == "RT" || p == "TO" || p == "KO" ? 3 : 0; }
        /// <summary>Straight sides are cut into short pieces, so that they can be bent.</summary>
        static PointF[] Fine(PointF[] p) { List<PointF> r = new List<PointF>(); for (int i = 0; i < p.Length; i++) { PointF a = p[i], b = p[(i + 1) % p.Length]; int n = Math.Max(1, (int)(Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)) / 9)); for (int k = 0; k < n; k++) r.Add(new PointF(a.X + (b.X - a.X) * k / n, a.Y + (b.Y - a.Y) * k / n)); } return r.ToArray(); }

        /// <summary>How high the numbers of this shirt are and where their upper edge is, in feet: what is left when a name of the real size stands over them.</summary>
        public static void Room(Style s, bool name, out double high, out double top)
        {
            double over = name ? (s.Above + s.NameHigh / 2 + 2.2) / 100 : .14; high = Math.Min(Tall, (Roof - Foot) / (1 + over)); top = Math.Min(Roof - high * over, name ? 3.38 : 3.51);
        }

        /// <summary>Paints name and number for a shirt of this colour; name "" or number "": without. The origin of g is the upper left corner of the piece, size: pixels in a foot.</summary>
        public static void Paint(Graphics g, double size, Style s, string name, string number, int shirt)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; double wide, high, top, side = 0; Room(s, name != "", out high, out top); if (number != "")
            {
                int[] ink = Readable(s.NumInk, shirt); Face f = Of(s.Number); double edge = Broad(s.NumInk, ink, shirt, s.NumEdge, 4.4); List<Letter> p = Row(number, f, 0, s.Gap, out wide); double k = high / 100, kx = Math.Min(k, 1.62 / wide); side = wide * kx / 2; Func<Letter, PointF, PointF> on = delegate(Letter l, PointF q) { return P((Half + (l.X + q.X - wide / 2) * kx) * size, (High - top + q.Y * k) * size); };
                if (f.Inlay) { int line = s.NumInk[1]; ink = Readable(new int[] { s.NumInk[0], -1, -1 }, shirt); if (Apart(line, ink[0]) < .3) line = Light(ink[0]) > .5 ? 0x134A8E : 0xFFFFFF; Sew(g, p, on, false, ink, size * k, 4.4, 0); double no; Sew(g, Row(number, f, s.NumEdge, s.Gap, out no), on, false, new int[] { line, -1, -1 }, size * k, 0, 0); }
                else Sew(g, p, on, false, ink, size * k, edge, s.Second);
            }
            if (name != "")
            {
                int[] ink = Readable(s.NameInk, shirt); Face f = Of(s.Name); double edge = Broad(s.NameInk, ink, shirt, s.NameEdge, 2.2); List<Letter> p = Row(name, f, 0, f.Gap, out wide); bool fan = s.Arch == 'r'; double k = high * s.NameHigh / 10000, kx = Math.Min(k, s.Wide * high / 100 / wide), r = Math.Max(s.Radius * high / 100, wide * kx / 2 / (fan ? 1.05 : .66)), mid = top + s.Above * high / 100 - (name.IndexOf('Ñ') >= 0 ? .05 : 0), far = 0; Func<Letter, PointF, PointF> on = delegate(Letter l, PointF q)
                {
                    double y = (50 - q.Y) * k, x = (l.X + q.X - wide / 2) * kx; if (!fan) return P(x, mid - r + Math.Sqrt(Math.Max(0, r * r - x * x)) + y); double a = (l.X + l.W / 2 - wide / 2) * kx / r, n = Math.Sin(a), c = Math.Cos(a); x = (q.X - l.W / 2) * kx; return P(n * r + c * x + n * y, mid - r + c * r - n * x + c * y);
                };
                // a long name must not touch the number: its arch gets flatter until it is free
                for (int i = 0; i < 40; i++) { bool free = true; far = 0; foreach (Letter l in p) foreach (PointF[] o in l.Ring) foreach (PointF q in o) { PointF e = on(l, q); far = Math.Max(far, Math.Abs(e.X)); if (number != "" && Math.Abs(e.X) < side + .07 * high && e.Y < top + .07 * high) free = false; } if (free) break; r *= 1.05; }
                if (far > Reach) kx *= Reach / far;
                Sew(g, p, delegate(Letter l, PointF q) { PointF e = on(l, q); return P((Half + e.X) * size, (High - e.Y) * size); }, !fan, ink, size * high / 100, edge, 0);
            }
        }
        /// <summary>An edge has the breadth of the real one; where it has to help on a shirt that the club did not wear, it is broader.</summary>
        static double Broad(int[] real, int[] ink, int shirt, double edge, double help) { return ink[1] < 0 ? 0 : ink[0] != real[0] || ink[1] != real[1] || Apart(ink[0], shirt) < Near ? Math.Max(edge, help) : edge; }
        /// <summary>The cloths over each other: second edge, edge, fill.</summary>
        static void Sew(Graphics g, List<Letter> p, Func<Letter, PointF, PointF> on, bool bent, int[] ink, double k, double edge, double second)
        {
            using (GraphicsPath path = new GraphicsPath(FillMode.Winding))
            {
                foreach (Letter l in p) foreach (PointF[] r in l.Ring) { PointF[] q = bent ? Fine(r) : r, o = new PointF[q.Length]; for (int i = 0; i < q.Length; i++) o[i] = on(l, q[i]); path.AddPolygon(o); }
                for (int i = 2; i > 0; i--) if (ink[i] >= 0) using (System.Drawing.Pen n = new System.Drawing.Pen(Color.FromArgb(255, Color.FromArgb(ink[i])), (float)((edge + (i == 2 ? second : 0)) * 2 * k))) { n.LineJoin = LineJoin.MiterClipped; n.MiterLimit = 1.7f; g.DrawPath(n, path); }
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(ink[0])))) g.FillPath(b, path);
            }
        }
    }
}
