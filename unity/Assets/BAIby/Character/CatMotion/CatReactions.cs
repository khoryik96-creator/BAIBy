using System;
using System.Collections.Generic;
using System.Globalization;

namespace BAIby.Character
{
    // The four full-body answers of a cat that was tapped too often, as GPT animated them (art/cat-reactions, the source pack
    // of the branch art/cat-motion-full-color): six swats standing up, a high pounce, a wiggle and dash, three swats sitting.
    public enum CatReaction { StandingSix, HighPounce, WiggleDash, SeatedTriple }

    // When everything in a reaction happens. Each starts and ends in the same sitting pose.
    public static class CatReactions
    {
        public const int Count = 4;

        private static readonly float[] Lengths = { 4, 2.4f, 2.4f, 2.2f };
        // The moments a paw lands.
        private static readonly float[][] Blows =
        {
            new[] { .87f, 1.17f, 1.46f, 2.16f, 2.4f, 2.91f }, new[] { 1.28f }, new[] { 1.18f, 1.49f }, new[] { .66f, .9f, 1.24f },
        };

        public static float Length(CatReaction reaction) => Lengths[(int)reaction];
        // With the time it takes to go back to the sitting portrait (Blend).
        public static float Whole(CatReaction reaction) => Lengths[(int)reaction] + .15f;
        // Its last paw has landed: from here on it sits down again, and another reaction may be lined up to follow on it...
        public static float Calms(CatReaction reaction) => Blows[(int)reaction][Blows[(int)reaction].Length - 1] + .15f;
        // ...from here, where it sits as every reaction starts and its portrait does not show yet.
        public static float Sits(CatReaction reaction) => Lengths[(int)reaction] - .1f;
        public static IReadOnlyList<float> Hits(CatReaction reaction) => Blows[(int)reaction];

        // Each row: the time, then the body's place across and down, the head's tilt, the hips' place across, how far it stands
        // up, how low it crouches, its height off the ground, the tail's flick, the way it travels and its size.
        internal static float[][] Body(CatReaction reaction) => Bodies[(int)reaction];
        // Each row: the time, then the elbow, the wrist, the paw's turn in degrees, its size and how much of its pads show.
        internal static float[][] Right(CatReaction reaction) => Rights[(int)reaction];
        internal static float[][] Left(CatReaction reaction) => Lefts[(int)reaction];
        // The time, then how far the head tips back and how far it leans: only the standing cat looks down its nose.
        internal static readonly float[][] Nods = Track(@"
            0 0 0 | .712 0 0 | .79 .28 -1 | .902 0 0 | 1.31 .16 -2 | 1.456 0 1 | 1.69 0 0 | 1.847 .62 6 | 1.954 1 9 | 2.045 .91 7 |
            2.167 0 -3 | 2.28 .18 -3 | 2.411 0 0 | 2.56 .12 1 | 2.737 .89 7 | 2.787 .86 6 | 2.916 0 -3 | 3.09 0 0 | 4 0 0");
        // The dash's lunge, a paw thrown ahead and then the other.
        internal static readonly float[][] Lunge = Track("0 0 | .982 0 | 1.148 1 | 1.32 0 | 1.427 0 | 1.5 -.8 | 1.59 0 | 2.4 0");

        // A move is laid over the cat's sitting portrait: it comes in over it, hides it, and lets it come back at the end, while
        // the head glides from its place in the one to its place in the other. How much of each shows and how far the head has
        // come, from 0 to 1. `follows`: it follows on another move, so there is no portrait to come in over.
        internal static (float Move, float Portrait, float Settle) Blend(CatReaction reaction, float time, bool follows = false)
        {
            var near = follows ? Whole(reaction) - time : MathF.Min(time, Whole(reaction) - time);
            float glide = Cut(near / .2f);
            return (Cut(near / .1f), 1 - Cut((near - .06f) / .1f), glide * glide * (3 - 2 * glide));
        }

        private static float Cut(float t) => t < 0 ? 0 : t > 1 ? 1 : t;

        // What the face does: how hard it strikes, how far it draws back first, where it looks and how wide the mouth is open.
        internal static (float Strike, float Back, float Look, float Jaw) Face(CatReaction reaction, float time)
        {
            float strike = 0, back = 0, look = 0, jaw = 0, slow = reaction == CatReaction.HighPounce ? 1 : 0;
            var hits = Blows[(int)reaction];
            for (var i = 0; i < hits.Length; i++)
            {
                var t = time - hits[i];
                strike = MathF.Max(strike, Bell(t, .075f + .06f * slow));
                back = MathF.Max(back, Bell(t + .145f, .108f));
                jaw = MathF.Max(jaw, Bell(t + .057f, .1f + .073f * slow));
                look += Bell(t + .097f, .1f) * (reaction == CatReaction.StandingSix && i % 2 == 1 ? 1 : -1);
            }

            return (Step(strike), Step(back), Step(look), Step(jaw));
        }

        // The face has 24 steps from calm to its utmost, as GPT drew it.
        private static float Step(float amount) => MathF.Floor(amount * 24 + .5f) / 24;

        private static float Bell(float t, float width) => MathF.Exp(-(t / width) * (t / width));

        // A track's values at a time, in smooth curves that never overshoot a key.
        internal static void At(float[][] track, float time, float[] into)
        {
            var next = 0;
            while (next < track.Length && track[next][0] <= time)
                next++;
            if (next == 0 || next == track.Length)
            {
                var end = track[next == 0 ? 0 : next - 1];
                for (var i = 1; i < end.Length; i++)
                    into[i - 1] = end[i];
                return;
            }

            float[] a = track[next - 1], b = track[next], before = track[Math.Max(0, next - 2)];
            var after = track[Math.Min(track.Length - 1, next + 1)];
            float span = b[0] - a[0], u = (time - a[0]) / span, v = 1 - u;
            float spanBefore = next > 1 ? a[0] - before[0] : 1, spanAfter = next < track.Length - 1 ? after[0] - b[0] : 1;
            for (var i = 1; i < a.Length; i++)
            {
                float x = a[i], y = b[i], slope = (y - x) / span;
                float left = Even(slope, (x - before[i]) / spanBefore), right = Even(slope, (after[i] - y) / spanAfter);
                into[i - 1] = x + (y - x) * u * u * (3 - 2 * u) + span * u * v * (left * v - right * u);
            }
        }

        private static float Even(float x, float y) => x * y <= 0 ? 0 : 2 * x * y / (x + y);

        private static float[][] Track(string keys)
        {
            var rows = keys.Split('|');
            var track = new float[rows.Length][];
            for (var i = 0; i < rows.Length; i++)
                track[i] = Array.ConvertAll(rows[i].Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries),
                    x => float.Parse(x, CultureInfo.InvariantCulture));
            return track;
        }

        private static readonly float[][] StandingBody = Track(@"
            0 0 0 0 0 0 0 0 0 0 1 | .2 0 0 0 0 0 0 0 0 0 1 | .34 0 30 0 0 0 .14 0 .5 0 1 | .53 -4 -101 -2 9 .77 0 0 .1 0 1 |
            .64 -6 -151 -4 5 1 0 0 -.36 0 1 | .78 -14 -143 -6 4 .96 0 0 -.5 0 1 | .908 -20 -113 4 11 .83 0 0 -.12 0 1 |
            1.04 12 -149 6 -5 .99 0 0 .46 0 1 | 1.168 21 -99 -4 -9 .79 0 0 .2 0 1 | 1.317 -9 -143 -4 3 .95 0 0 -.1 0 1 |
            1.44 -20 -106 3 10 .81 0 0 -.36 0 1 | 1.53 -13 -97 4 6 .77 0 0 -.49 0 1 | 1.708 3 -122 0 -2 .88 0 0 -.28 0 1 |
            1.92 12 -142 4 -6 .995 0 0 .43 0 1 | 2.021 18 -144 5 -9 1 0 0 .54 0 1 | 2.175 23 -103 -4 -10 .81 0 0 .29 0 1 |
            2.303 -14 -137 -5 8 .96 0 0 .07 0 1 | 2.42 -20 -107 3 9 .83 0 0 -.33 0 1 | 2.55 3 -126 1 0 .93 0 0 -.43 0 1 |
            2.714 18 -145 7 -12 1 0 0 -.15 0 1 | 2.902 29 -81 -6 -9 .69 0 0 .47 0 1 | 2.977 19 -92 -4 -6 .73 0 0 .53 0 1 |
            3.07 6 -119 -1 1 .87 0 0 .24 0 1 | 3.11 1 -123 1 0 .9 0 0 -.28 0 1 | 3.345 0 34 0 0 0 .19 0 .35 0 1 |
            3.51 0 -6 0 0 .04 0 0 .16 0 1 | 3.73 0 0 0 0 0 0 0 0 0 1 | 4.05 0 0 0 0 0 0 0 0 0 1");

        private static readonly float[][] StandingRight = Track(@"
            0 291 458 268 553 0 1 0 | .21 291 458 268 553 0 1 0 | .34 307 425 268 523 0 1 0 | .48 321 442 270 523 8 1 0 |
            .6 323 422 273 438 22 1 0 | .7 330 390 312 360 52 1.04 0 | .785 331 364 363 308 85 1.05 0 |
            .826 323 364 330 277 144 1.2 .88 | .87 278 387 227 341 133 1.36 .84 | .927 227 421 147 473 39 1.2 0 |
            .976 245 423 171 481 19 1 0 | 1.1 304 425 262 459 15 1 0 | 1.21 316 416 282 413 28 1 0 |
            1.282 330 390 312 360 52 1.04 0 | 1.342 339 376 368 312 89 1.02 0 | 1.388 323 376 321 295 146 1.19 .88 |
            1.425 275 392 221 367 123 1.31 .61 | 1.479 211 426 113 445 59 1.17 0 | 1.523 232 425 146 474 24 1.05 0 |
            1.66 309 432 263 463 24 1 0 | 1.81 321 426 276 435 19 1 0 | 1.967 323 412 285 406 36 1 0 |
            2.136 332 436 289 459 14 1 0 | 2.211 328 395 310 362 53 1 0 | 2.293 346 383 371 317 86 1.06 0 |
            2.335 317 357 317 282 144 1.22 .95 | 2.375 273 378 213 355 118 1.35 .7 | 2.424 226 417 144 460 42 1.15 0 |
            2.478 241 426 171 477 25 1 0 | 2.603 311 422 258 455 19 1 0 | 2.748 322 427 287 441 21 1 0 |
            2.882 339 438 309 463 14 1 0 | 3.041 313 424 267 449 15 1 0 | 3.15 323 422 273 438 22 1 0 |
            3.248 310 451 284 537 4 1 0 | 3.345 302 432 268 519 0 1 0 | 3.51 292 460 268 559 0 1 0 |
            3.73 291 458 268 553 0 1 0");

        private static readonly float[][] StandingLeft = Track(@"
            0 291 458 268 553 0 1 0 | .21 291 458 268 553 0 1 0 | .34 306 426 268 523 0 1 0 | .51 316 457 267 540 9 1 0 |
            .644 323 422 273 438 22 1 0 | .75 326 431 281 448 19 1 0 | .918 320 414 269 428 12 1 0 |
            .982 330 390 312 360 52 1.04 0 | 1.064 345 364 375 279 90 1.05 0 | 1.105 310 355 317 267 148 1.19 .96 |
            1.148 267 384 203 352 127 1.35 .7 | 1.21 218 410 133 454 37 1.16 0 | 1.27 239 431 174 480 21 1 0 |
            1.405 323 422 273 438 22 1 0 | 1.532 324 429 280 456 16 1 0 | 1.701 315 418 268 427 20 1 0 |
            1.861 326 405 293 382 42 1 0 | 1.979 340 381 344 344 67 1 0 | 2.048 342 362 376 277 102 1.06 .05 |
            2.095 321 353 319 271 154 1.21 .97 | 2.135 277 384 227 342 128 1.35 .84 | 2.193 221 415 141 469 31 1.14 0 |
            2.236 246 426 184 468 19 1 0 | 2.355 321 432 284 441 18 1 0 | 2.481 323 421 278 414 28 1 0 |
            2.611 330 390 312 360 52 1.04 0 | 2.728 348 357 376 271 98 1.04 0 | 2.766 355 342 387 247 122 1.07 .32 |
            2.815 322 343 333 248 161 1.26 .99 | 2.857 269 378 217 324 134 1.4 .84 | 2.901 212 407 115 415 80 1.27 .04 |
            2.948 203 422 102 464 38 1.15 0 | 2.992 225 433 143 486 21 1.04 0 | 3.101 302 436 244 462 12 1 0 |
            3.13 323 427 272 460 4 1 0 | 3.24 304 445 268 537 0 1 0 | 3.345 302 432 268 519 0 1 0 |
            3.51 292 460 268 559 0 1 0 | 3.73 291 458 268 553 0 1 0");

        private static readonly float[][] PounceBody = Track(@"
            0 0 0 0 0 0 0 0 0 0 1 | .16 0 0 0 0 0 0 0 0 0 1 | .31 0 41 1 0 0 .2 0 .56 0 1 | .54 0 -138 -1 0 .94 0 0 .19 0 1 |
            .646 0 -154 -3 0 1 0 0 -.41 0 1 | .757 1 -128 -1 0 .92 0 0 -.42 0 1 | .857 0 -71 1 0 .63 0 0 -.08 0 1 |
            .966 0 -143 0 0 .84 0 58 .32 0 1.065 | 1.045 0 -137 0 0 .42 0 136 .4 0 1.16 |
            1.145 0 -43 1 0 .02 .15 143 .21 0 1.22 | 1.246 0 97 0 0 0 .68 84 -.23 0 1.24 | 1.33 0 151 0 0 0 1 34 -.6 0 1.21 |
            1.403 0 134 -1 0 0 .85 0 -.48 0 1.19 | 1.59 0 117 -3 0 0 .75 0 .06 0 1.17 | 1.81 -8 46 2 10 0 .27 0 .42 0 1.12 |
            2.03 6 5 -1 -6 0 0 0 .09 0 1.04 | 2.25 0 0 0 0 0 0 0 0 0 1 | 2.4 0 0 0 0 0 0 0 0 0 1");

        private static readonly float[][] PouncePaws = Track(@"
            0 291 458 268 553 0 1 0 | .16 291 458 268 553 0 1 0 | .31 311 423 268 512 0 1 0 | .48 316 450 280 519 4 1 0 |
            .62 323 422 273 438 22 1 0 | .747 330 390 312 360 52 1.04 0 | .855 321 417 272 432 16 1 0 |
            .96 342 405 350 389 25 1.08 0 | 1.05 353 392 367 351 146 1.26 .9 | 1.126 341 397 351 337 173 1.47 1 |
            1.18 332 413 330 396 140 1.41 .91 | 1.248 331 407 329 430 13 1.29 0 | 1.33 327 348 302 382 2 1.12 0 |
            1.403 341 380 305 416 3 1.08 0 | 1.59 339 396 307 433 3 1.06 0 | 1.81 306 435 290 505 0 1 0 |
            2.03 294 457 272 548 0 1 0 | 2.25 291 458 268 553 0 1 0");

        private static readonly float[][] DashBody = Track(@"
            0 0 0 0 0 0 0 0 0 0 1 | .13 0 0 0 0 0 0 0 0 0 1 | .355 0 116 -5 7 0 .69 0 -.07 0 1 |
            .507 -9 153 -3 31 0 .95 0 -.42 0 1 | .64 -4 144 1 -32 0 .9 0 -.09 0 1 | .76 -12 153 -2 35 0 .98 0 -.49 0 1 |
            .862 -6 149 1 -22 0 1 0 -.16 0 1 | .981 -19 169 -5 26 0 1 0 -.5 0 1 | 1.073 -31 54 -7 7 0 .28 24 -.04 -27 1.05 |
            1.159 -34 19 -5 14 0 .12 92 .3 -77 1.125 | 1.27 -17 142 4 32 0 .81 55 .59 -114 1.135 |
            1.328 -15 165 5 31 0 1 12 .32 -120 1.12 | 1.45 -10 128 3 26 0 .8 0 -.45 -122 1.11 |
            1.59 -23 151 -6 14 0 .95 0 -.1 -117 1.1 | 1.76 3 109 -2 9 0 .71 0 .03 -105 1.08 |
            1.94 14 18 3 -15 0 .14 18 .3 -52 1.03 | 2.1 2 23 1 0 0 .14 0 -.2 0 1 | 2.28 0 0 0 0 0 0 0 0 0 1 |
            2.4 0 0 0 0 0 0 0 0 0 1");

        private static readonly float[][] DashPaws = Track(@"
            0 291 458 268 553 0 1 0 | .13 291 458 268 553 0 1 0 | .355 327 398 288 436 3 1.04 0 |
            .51 338 364 294 399 2 1.06 0 | .98 342 351 297 381 0 1.07 0 | 1.075 330 410 307 455 20 1.12 0 |
            1.155 338 399 329 382 95 1.25 .75 | 1.221 331 398 299 414 48 1.29 .35 | 1.27 325 369 280 400 12 1.19 0 |
            1.33 321 353 271 377 7 1.16 0 | 1.45 330 384 276 413 5 1.12 0 | 1.59 319 353 265 394 6 1.1 0 |
            1.76 322 401 267 440 1 1.04 0 | 1.94 307 431 285 488 0 1.02 0 | 2.1 302 439 268 530 0 1 0 |
            2.28 291 458 268 553 0 1 0");

        private static readonly float[][] SeatedBody = Track(@"
            0 0 0 0 0 0 0 0 0 0 1 | .15 -1 2 0 0 0 0 0 .1 0 1 | .283 -8 6 -1 0 0 0 0 .6 0 1 | .406 -21 2 -3 0 0 0 0 1 0 1 |
            .535 -28 -9 -6 0 0 0 0 .71 0 1 | .592 -30 -7 -5 0 0 0 0 .49 0 1 | .684 -34 9 1 0 0 0 0 .12 0 1 |
            .748 -32 5 1 0 0 0 0 .04 0 1 | .82 -26 -3 -3 0 0 0 0 .04 0 1 | .926 -32 9 1 0 0 0 0 -.15 0 1 |
            1.01 -27 3 -1 0 0 0 0 -.22 0 1 | 1.102 -28 -12 -6 0 0 0 0 .05 0 1 | 1.152 -31 -10 -5 0 0 0 0 .28 0 1 |
            1.255 -40 18 4 0 0 0 0 .66 0 1 | 1.313 -39 19 5 0 0 0 0 .7 0 1 | 1.448 -25 3 2 0 0 0 0 .45 0 1 |
            1.544 -15 -1 -1 0 0 0 0 .08 0 1 | 1.704 -4 5 0 0 0 0 0 -.15 0 1 | 1.88 0 0 0 0 0 0 0 .15 0 1 |
            2.16 0 0 0 0 0 0 0 0 0 1");

        private static readonly float[][] SeatedPaws = Track(@"
            0 291 458 268 553 0 1 0 | .205 291 458 268 553 0 1 0 | .276 300 455 264 543 5 1 0 | .34 311 441 261 486 14 1 0 |
            .39 320 421 278 428 34 1 0 | .431 318 410 293 392 47 1 0 | .467 328 395 323 351 66 1 0 |
            .51 341 385 366 315 88 1 0 | .553 346 378 381 293 109 1.01 .02 | .577 342 374 374 285 121 1.055 .12 |
            .603 325 372 324 281 142 1.17 .81 | .626 299 381 254 321 140 1.28 .89 | .65 268 403 196 402 84 1.28 .08 |
            .68 250 413 188 477 31 1.16 .04 | .703 259 414 213 486 12 1.06 0 | .73 288 402 249 440 20 1.02 0 |
            .762 318 393 301 371 52 1.015 0 | .8 335 385 355 324 89 1.045 .01 | .817 338 380 359 313 105 1.08 .08 |
            .843 316 372 315 301 138 1.19 .8 | .865 296 385 251 344 133 1.28 .78 | .888 272 403 211 420 74 1.28 0 |
            .914 260 413 203 473 23 1.13 0 | .932 269 415 217 479 9 1.05 0 | .973 301 406 264 423 25 1.01 0 |
            1.005 318 396 311 368 53 1 0 | 1.049 334 384 372 319 86 1 .01 | 1.101 344 373 389 285 104 1.015 .04 |
            1.128 341 367 381 270 123 1.06 .18 | 1.155 318 363 319 268 146 1.19 .81 | 1.177 290 372 236 311 144 1.31 .84 |
            1.2 259 399 167 401 92 1.3 0 | 1.23 241 420 147 473 43 1.17 .03 | 1.263 240 428 155 503 21 1.05 0 |
            1.31 257 428 182 501 7 1 0 | 1.398 292 421 241 464 13 .98 0 | 1.47 304 417 264 449 16 1 0 |
            1.54 307 422 270 454 13 1 0 | 1.64 301 449 270 522 2 1 0 | 1.69 294 462 269 555 0 1 0 |
            1.78 291 458 268 553 0 1 0 | 2.18 291 458 268 553 0 1 0");

        private static readonly float[][][] Bodies = { StandingBody, PounceBody, DashBody, SeatedBody };
        private static readonly float[][][] Rights = { StandingRight, PouncePaws, DashPaws, SeatedPaws };
        private static readonly float[][][] Lefts = { StandingLeft, PouncePaws, DashPaws, SeatedPaws };
    }
}
