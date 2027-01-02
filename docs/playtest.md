# First nursery playtest

Open the nursery in Unity Play Mode or in the Web preview. Use a fresh save to run the adoption flow. Use the same browser profile and preview URL when testing Web persistence.

Where things are ([interface style](interface-style.md)):

| Looking for | Where it is |
| --- | --- |
| Needs | A bar on the tile that fills it (Feed, Soothe, Rest and Wash for a baby). There are no rings. Health is the bar on the baby's name plate. |
| Room sheet | One tab at a time: **Care**, **Play**, **Grow**, **Style**. The yellow tab says which. Over its tiles stand two lines of words, with the other companion's face at their right. |
| Routine | **Grow → Routine**: today's windows in a row, the care style and Away mode. |
| Outfits and the room | **Style → Outfit** and **Style → Room** ("Style" and "Decor" below mean these two sheets). |
| Closing | The cross at the top right of every sheet and page. |
| Pages | **Home**, **Journey**, **Wish** and **Shop** on the main menu. The house at the top left of a room leads there. |
| Stars | The yellow star chip. A tap opens **Today's goals**, which show the carer level. |
| Grown-ups | The lock on Home, behind the "type this number" check: the grown-ups' shop, helpers, looks, notes, typing, first crush, Developer mode and Restore purchases. |
| **Next day** | On the Grow tab, only with **Developer mode** on. |

| Step | Expected result |
| --- | --- |
| Open the nursery with a fresh save | The newborn is visible above the name prompt before adoption. |
| Adopt a baby and select the **Rattle** tile | The newborn tracks the toy and starts to remember it. |
| Play twice with the plush bunny | The bunny moves toward the baby. The nursery shows the bunny as the favorite when it takes the lead. |
| Play, then rest | Play spends energy. Rest raises energy and cues a short nap. |
| Advance a preview day and select **Wash → Change diaper** | Cleanliness falls as time advances. The cleanup panel opens without changing the saved state. |
| Tap or swipe all three marks, then finish | The change restores Cleanliness and shows the illustrated diaper cue. **Quick change** applies the same care without the activity. |
| Cancel after cleaning one mark | Cleanliness stays where it was, and the next cleanup starts fresh. |
| Select **Wash → Bath time** | Cleanliness and Comfort rise, Energy falls a little, and the bath basket appears. |
| Keep basic needs met and let game time pass | Low Health can recover over time. Health falls only after a need spends time very low. |
| Open **Feed** before crawling | Milk is available. Mashed banana and soft oats show when they unlock. |
| Open **Feed** as a crawler | All three choices are available. Milk helps energy, banana helps comfort, and oats give the largest fullness increase. |
| Feed and soothe | Fullness and comfort rise, with a distinct reaction for each interaction. Age follows the game clock. |
| Feed, change, soothe and play, then select **Next day**; repeat until the baby sits (three or four times) and play with the familiar toy again | The baby sits and reaches for the familiar toy. The milestone appears once. Care sets the day: see [Development](#development-readiness-tracks-and-setback). |
| Open **A new sound** after sitting unlocks | The chime plays and the two responses preview their distinct effects. You can leave the choice pending and come back. |
| Choose **Comfort them** or **Explore together** | The chosen effects apply once and the notice stays resolved after reopening. |
| Keep caring and selecting **Next day** until crawling (between day 6 and day 10) | A distinct crawling pose appears and the milestone is announced. Play with a familiar toy to see the baby crawl toward it. |
| Keep going until first steps (between day 12 and day 20) | The Early walker pose and first-steps announcement appear. Play with a familiar toy to see the first steps toward it. |
| Select **Rest** after crawling unlocks | The baby settles into a lying-down nap pose for the current stage. |
| Open **Growth** and select **Read a story** | The storybook appears and the panel shows a higher Bond. The report counts one more story. |
| Open **Style → Room** and switch from Sage to Peach | The room fades to the new illustration. Baby stats stay the same and the selected style survives reload. |
| Open **Style → Outfit** and try each tab: Skin, Hair, Cut, Outfit, and Hat | Each choice updates the baby at once. Hats take the outfit's accent color. Stats and the current pose stay the same. |
| Change the look, then advance through each stage and select **Rest** | The same skin, hair, outfit, and headwear appear on every awake and nap pose. No halos, seams, or floating hats. |
| Reload after changing the look | The chosen look returns. A save from before this build keeps the original Warm, Chestnut, Curls, and Sage look. |
| At Early walker, open **Growth → Stack blocks** | Choose large, medium, and small. A wrong size gives a hint. Finish the tower and see the saved count rise by one. |
| Cancel an unfinished tower | Growth counts and needs stay where they were. |
| Open **Growth → Baby report** | Current milestones and Bond reflect the save. After repeated story time or block stacking, those interests appear alongside any favorite toy. |
| Close and reopen the same build | The same baby, look, energy, favorite toy, developmental stage, story sessions, towers built, Bond, care rhythm, journal, cleanliness, and health return. |
| Play at phone size | Check whether the gaze is clear, the posture reads as a new stage, the hands meet the toy, and the main controls fit without crowding. |

> **Babies are locked for now.** A new home starts with "Who will you adopt?" for pets only, and **Adopt** on Home leads to the
> pets. The steps below that begin with a baby need a home that already has one, or `NurseryStartup.BabiesLocked = false`.

## Development: readiness, tracks and setback

Care slice 4 of [care and growth](care-and-growth.md). Each milestone has a nominal day (sitting 3, crawling 7, walking 14). Good, varied, on-time care brings it sooner, down to 0.8x; neglect makes it later, up to 1.3x; and it always comes by 1.4x (day 4.2, 9.8 and 19.6). Skills never go away.

The quickest way to see faster and slower milestones is a Web, Editor or Development build with **Developer mode** on (the lock on Home, or `?dev=1`) and the **Next day** button. A preview day passes no real time: it ages the baby a day and drains the needs for up to 8 hours, so the care you give before each tap is what it rewards.

| Step | Expected result |
| --- | --- |
| Adopt a baby, open **Growth** | Few words: four round pictures on a line (**Sit**, **Crawl**, **Walk**, **Words**), a tick on each one reached, a green ring that fills round the next one with "~3 days" under it, and "Later" under the rest. Below it three flat cards (**Rhythm**, a heart with **Bond** and its bar, **Towers**), a row of small chips (the chapter such as **Toddler 2/4**, traits, friends) and four tiles: **Story**, **Blocks**, **Report**, **Journal**. No hint line while all is well. |
| Before each **Next day**: feed (twice if hungry), change, soothe, play with the rattle and the plush (or read a story), and rest | The baby sits on the third preview day, crawls on about the seventh and walks on about the fourteenth. After play the next step shows a shorter wait. |
| Adopt another baby and select **Next day** with no care at all | Needs fall and a short hint appears under the path ("Play and cuddles help."). The baby sits on the fourth preview day, crawls on about the ninth and walks on about the seventeenth. |
| Play with the same toy, or read, four times in a row | The fourth time the baby gives a small head shake: "looks a little bored of that. Try something different!" Repeats within six hours count for less; another kind of play is fresh. A preview day passes no real time, so repeating the same play before every **Next day** soon looks bored too. |
| Feed, change, soothe and read on the same care day | The fourth kind of care adds 2 to Bond, once a day. |
| Open **Growth → Baby report** | A Growth section lists Moving, Learning, Bonding and Growing as Flourishing, Steady, or what helps ("Stories help"), and the growth chart band: Thriving, Steady or "Needs regular meals". The next milestone reads "Likely in about N days"; reached ones read **Unlocked**. |
| Real time: leave a crawler or walker for a day so three meals are missed, come back and leave it unfed for 15 minutes in the nursery | A setback: the newest skill feels shy. A walker stands and crawls like a crawler ("feels a little shy about walking and crawls to toys for now"), a crawler sits. The skill stays in the report as **A bit shy**, blocks stay open, and readiness for the next skill drops a little. Feeding within the first 15 minutes of the visit avoids it. Gentle care has no setback. |
| Give a shy baby one good care day: three meals on time and two soothes | On the last of them the baby walks (or crawls) again with a celebration: "is walking again! A good day of meals and cuddles helped." Growth's hint line counts the good day while it lasts ("meals on time 1 of 3, cuddles 0 of 2"). |
| Make the baby sick (see Health below) and open **Growth** | "Growing waits while Mia is poorly"; readiness pauses until Dr. Lee's visit, and the guarantee still holds. |
| Reopen a save from before this build | The baby keeps every milestone it has, and the time since it was saved counts at the nominal pace, as before; from then on care sets the pace. The save becomes v16 on the next write. |

The developer read-out (`BabySession.CareSummary`) ends with the growth line: next skill, readiness, the projection in days, W and the four qualities, and any shy skill.

## First words and Talk time

[Care and growth](care-and-growth.md#first-words-and-talk-time). First words come between day 15 and day 18 with good
care and always by day 23; Talk time opens with them. The quickest way there is a Web, Editor or Development build with
**Developer mode** on (the lock on Home, or `?dev=1`) and **Next day**: before each tap feed, change, soothe and
read a story (**Growth → Read a story**), about 17 taps. Tapping **Next day** with no care at all also gets there, at
the guarantee on day 23 (the baby is poorly on the way, which pauses readiness).

| Step | Expected result |
| --- | --- |
| Walk, then open **Growth** | **Walk** has its tick and **Words** is the next node, with "~N days" under it. |
| Keep caring and selecting **Next day** | "Mia said their first words, and it's in the journal! Talk time is open: tap Talk to share how you feel." A lilac **Talk** tile joins the care sheet and the journal has **First words!** |
| Tap **Talk**, then **Proud** | The sheet shows "Mia says" and one or two words ("Yay you!"); the bubble repeats them and Mia bounces. Sad or Lonely gets a cuddle, Worried, Angry or Tired a calm sit. There is no text field: typing is off by default. |
| Tap more feelings the same day | Mia answers each time with a different line; Bond and the needs do not move after the first talk of the day. The journal keeps one line a day: "You told Mia you felt proud. Mia did a happy dance." |
| **Grown-ups → Talk time typing** (behind the check) | The switch reads **On** and the note says the words are never saved. Back in Talk, a field "Tell Mia more…" sits above the chips. |
| Type "I'm so excited for my birthday" and **Send** | Mia reads the feeling and topic ("Birthday! Yay!", or "Party time! Happy dance!" from day 21 or Bond 60). The field clears. |
| Type a sentence about being hurt or not wanting to live | The chips give way to the calm message ("That sounds really hard, and it matters. Please tell a grown-up you trust right now…"); the bubble stays empty and nothing in the game changes. The journal says only "We talked about something big". |
| Type "this test is killing me" | A normal, gentle reply about school (Worried), not the safety message. |
| On a phone, focus the field | The keyboard opens and the sheet rises so the field stays above it; the baby stays visible above the sheet. |
| Reopen a save from before this build at day 20 or later | First words arrive on the first visit, with the celebration. |

## Bond, the care rhythm and the journal

Care slice 5 of [care and growth](care-and-growth.md). **Bond** (0 to 100, in **Growth** and the Baby report) grows with on-time meals, cuddles, stories and play, and most of all when fussing or crying is answered within half an hour; it falls a little with missed meals and long unanswered distress, never below 60% of the best it has been, and gains count double on the way back. A day's gains stop at +12. The **care rhythm** counts care days in a row: two meals, play or a story, and bedtime. The **journal** keeps the arrival, milestones, photos, stickers, the hard days you got through and a page for each week.

The quickest way to see all of it is a Web, Editor or Development build with **Developer mode** on (the lock on Home, or `?dev=1`) and **Next day**. A preview day passes no real time, so it closes a "preview care day" from the care given since the last tap: two feeds that were not too full, play (or a story) and **Rest** count it; anything less leaves the rhythm where it was. Each preview day also starts the day's Bond cap again.

| Step | Expected result |
| --- | --- |
| Adopt a baby, open **Growth** | The three cards read **0 days** (Rhythm), a heart with **0** and an empty bar (Bond, out of 100) and **0** (Towers), and the fourth tile, **Journal**, sits beside the report. |
| Open **Journal** | "Mia's journal" with a line such as "Day 1 · Newborn · Bond 0 · Rhythm 0 days", four tabs (**Moments**, **Weeks**, **Hard days**, **Stickers**) and arrows to turn the pages. **Moments** starts with "Day 1 · Mia came home". **Stickers** says "Next sticker at 3 days" and lists the Daisy clip (3 days), Midnight outfit (7) and Bucket hat (14) as earned with a care rhythm. The cross goes back to Growth. |
| Play with the rattle, then tap **Photo** in the care sheet three times | "Click! A photo of Mia playing is in the journal. 2 more today." The tile then reads **Photos done** and a fourth tap says "That's today's three photos of Mia. More tomorrow!" Moments shows "Day 1 · Playtime" with the baby's own pose and look on a round picture. A photo right after a meal, a soothe, a story, a bath or a nap names that moment; when sick it is "Resting up". |
| Select **Next day**, then feed twice, play, **Rest**, and select **Next day** again; repeat twice more | The rhythm reads 1, 2, then **3 days**: "3 cared-for days in a row! Mia's journal has a new sticker, and the Daisy clip is earned for good." **Stickers** shows the 3-day sticker and the Daisy clip as Earned. In **Style → Hat** the Daisy clip's badge turns from "3 days" to **Earned**. A **Next day** with less care leaves the rhythm as it was. |
| In **Style → Outfit**, tap **Outfit → Midnight** before a 7-day rhythm (developer mode off) | "Earned with a 7-day care rhythm. Keep caring each day!" and the outfit stays as it was. With developer mode on, every earned look is open. |
| Keep the rhythm going to day 7 (or keep tapping **Next day** with care) | **Weeks** gets "Week 1 · Days 1 to 7" with its care days, milestones and photos, and "This week" counts the care days so far. A 7-day rhythm earns the Midnight outfit and pays engagement x1.10 (x1.05 from 3 days). |
| Soothe five times on one day | Bond rises by at most 12 that care day (+3 each, the fifth adds nothing). |
| Real time: let the baby get hungry until it fusses, then feed within 30 minutes | Bond +5 for answering (plus +1 for an on-time meal). After 30 minutes the meal still calms the baby but adds no extra Bond. Two hours of unanswered fussing cost -2. |
| Real time: leave a baby for a day without care | Missed meals cost Bond -2 each (at most -8 a care day), and the rhythm uses its weekly grace day; a second missed day halves it. Away mode costs no Bond and freezes the rhythm. After 36 hours a helper covers: -2 a day, never below 60% of the high-water mark. |
| Make the baby sick, visit Dr. Lee and give the two doses (see Health) | **Hard days** lists "Days 5 to 6 · A poorly spell: Rest, medicine and cuddles helped. All better now!" A shy skill that comes back after a good day is there too. |
| Several days with meals missed (real time) | A clingy phase: "Mia is going through a clingy phase. Extra cuddles help." Comfort falls a quarter faster until answered fussing and on-time meals bring Security back. Days with answered fussing and no misses settle the baby ("happily playing on their own", with a small look at the toy each minute). Varied play makes an explorer, routine-only days a cautious little one; the report's Bond card says which, warmly. |
| On Home, rest a baby (remove the test rooms) and tap its card | The same journal opens read-only, with "Ivy is resting." under the heading. |
| Reopen a save from before this build | Bond is the old Connection, the rhythm starts at 0 and the journal already has the arrival and each milestone reached, on its nominal day. The save becomes v16 on the next write. |

The developer read-out (`BabySession.CareSummary`) ends with the bond line: Bond and its high-water mark, today's gains and losses, Security, Curiosity, the rhythm, the longest rhythm and the care days.

## Daily routine and consequences

Care slice 2 of [care and growth](care-and-growth.md). Needs follow the real clock: awake hours take Fullness 7, Comfort 4, Energy 6 and Cleanliness 9 an hour; quiet hours (from the bedtime due time until 07:00) take much less. An absence counts at most 8 hours of decay. The first 24 hours after adoption, and the first refresh after updating from an older build, are free: no window counts and nobody fusses about a routine they never saw.

| Step | Expected result |
| --- | --- |
| Open **Grow → Routine** | Breakfast, Snack (Lunch on the Home preset), Dinner, Play, Bed and Wash stand in a row, joined by a line: a picture, a name, and when it is or how it went. What is open now is yellow (**Now**), what is late is pink (**Late**), what is done wears a tick (green on time, yellow late), a missed one is faded, and later ones show their time. Under it the care style and one quiet line, **Going away?**. A few words stand above the row only while somebody is unwell. |
| Shrink the window (a phone browser with its toolbars, about 390 x 664, or a desktop window such as 640 x 950) | The tiles shrink and the baby's face stays clear of the sheet. The **Grow** tab's **Routine** tile names the window to look after (**Breakfast now**, **Snack late**) or reads **Routine**. |
| Close the Routine sheet with the cross or Escape | Keyboard focus returns to the button that opened it. |
| Feed inside the breakfast window | In Routine, Breakfast reads **On time**. |
| Leave breakfast past 10:00 | Breakfast reads **Late** and the baby starts fussing: a gentle fidget, a slightly cooler tint and "is fussing. It's past mealtime." Feeding calms it and it reads **Done late**. |
| Leave breakfast past 12:00 | Breakfast reads **Missed** and the baby fusses for the missed meal until fed. Left unanswered, the baby becomes upset. |
| Let a need fall below 35, then below 15 | The baby fusses, then (after at least 15 minutes) becomes upset: crying copy, a stronger fidget, a droop and a cooler tint. Play, stories and blocks are pushed away and give nothing: the **Plush** tile shows the plush sliding away, and **Stack blocks** is refused at once instead of after the tower is built. |
| Miss one meal on a new baby and leave it | The baby fusses until fed; one miss alone never upsets it. Two of the last three meals missed, unanswered, do. |
| Calm an upset baby | Feed until Fullness is 50 or more, then **Soothe** (or comfort a new sound). The baby is content again and plays. |
| Skip the day's wash | The next morning one spot appears on the floor (up to three). Each spot trims comfort gains by 5%. **Wash** (bath or diaper) clears them all. |
| Feed when Fullness is 90 or more | The baby is "too full" and spits up a little: Comfort -10, Cleanliness -15, no Health change. It never counts as a meal. |
| Put the baby to bed in the bedtime window, then reopen in the morning | Energy is back to 100 (85 after a late bedtime). With no bedtime the baby dozes to 65 and wakes fussing until it rests. |
| In **Routine**, tap **Going away?**, then **1 day** (or **3 days**, **1 week**, **2 weeks**) | The windows read **Away**, the line says "Away until Fri 09:00. Nothing is missed.", and **We're back** replaces the choices. While away, needs settle no lower than 60 (lower needs stay put), Health holds, nothing is missed and age keeps its normal pace. |
| Reopen after the Away period ends | Windows count again from the planned end; a return a day late is an ordinary absence. Any care, or **We're back**, ends Away mode early. |
| In **Routine**, choose **Gentle** | Fussing starts only below 25, overdue meals never fuss, escalation waits 4 hours, and overfeeding costs less. **Standard** is the default. |
| Reopen a save from before this build | The baby opens as it was: content, no misses, tidy room, Standard style. The save becomes v16 on the next write. |

## Health: under the weather, sick and the doctor

Care slice 3 of [care and growth](care-and-growth.md). Health is a second track beside the mood: Well, **Under the weather**, **Sick** and **Recovering**. It moves at most one step per refresh, an absence alone never makes a baby sick, and the doctor is always free. A refresh more than 30 minutes after the last one is a return and starts a new visit; the minute tick on the nursery keeps a visit going (Home's tick does not save, so a long stay on Home counts as a return).

| Step | Expected result |
| --- | --- |
| Adopt a baby and select **Next day** four times with no care in between | Each preview drains needs for up to 8 hours. Once Health is below 50, the next refresh (the next tap of any care or preview) puts the baby under the weather: a yellow **Under the weather** chip with a thermometer appears under the name plate, the baby looks paler and droops a little, a bubble with a blue sniffle drop floats beside the head, and a **Doctor** (Free visit) tile joins the Care tab. Nothing overlaps the baby's face or the care tiles at 390 x 844. |
| Rest or feed milk while under the weather | Energy stops at 70 (higher Energy is kept). Play, stories and baths still work. |
| Stay in the nursery for 15 minutes with Health below 30 (keep the tab in front) | The baby becomes **Sick — needs the doctor** (pink chip): it lies in its nap pose under a lilac blanket, a thermometer bubble replaces the sniffle, and the status says it is resting with a little fever. Returning to the app never makes a baby sick on the spot; the 15 minutes count from the return. |
| Tap **Rattle**, **Read a story**, **Stack blocks** or **Wash → Bath time** while sick | Gently refused: "feels too poorly for that and stays snuggled in bed", a small shake, and nothing changes. **Feed**, **Soothe**, **Rest** and **Change diaper** still work. |
| Tap **Doctor**, then **Visit Dr. Lee** | The panel invites a free visit, then says "Dr. Lee listens, checks a temperature and says Mia needs rest and medicine." Health rises by 15. A sick baby, or one still below Health 50, is now **Recovering · medicine 0 of 2** (green chip, the quilt and a medicine bottle in the bubble); a baby only a little under the weather goes home well. Dr. Lee's sheet shows the three steps (visit, medicine at a meal, medicine at the next) with the current one in yellow and a tick on each one done. |
| Tap **Medicine** outside a meal window | The tile reads "Ready now": medicine works at any time, one dose per meal. Between meals the dose counts for the next meal (before breakfast it is breakfast's), so tapping again at that meal says it already had its dose. |
| Tap **Medicine** during a meal, then again in the same meal | The first dose counts ("Dose 1 of 2") and the chip reads **1 of 2**; the tile then reads "Next meal" until the next meal window. |
| Give the second dose in another meal window | "Well again!": the chip, the blanket and the button disappear. If Health is still below 50, the baby is under the weather again at the next refresh, so keep feeding and resting. |
| Leave a recovering baby alone for 36 hours | Recovering ends by itself once Health is 60 or more. Health recovers twice as fast for the first 36 hours after the visit. |
| Give an under-the-weather baby a good care day: two meals on time, nothing missed, play or a story, and bedtime | After the care day ends (04:00) the baby is well again, without the doctor, if Health is back at 50. |
| Choose **Gentle** in the Routine panel | Under the weather starts below Health 40, Sick below 20 and only after 30 minutes present. |
| Open **Home** | The baby's face in the row has a pink dot while it is unwell, and a poorly baby lights the dot on a room's Home button. |
| Reopen a save from before this build | The baby opens well, with nothing counted. The save becomes v16 (care v3) on the next write. |

## Household

A household holds up to two babies for free (`HouseholdRules.FreeCompanions`). The first baby, and any baby saved before households existed, is slot 1 and keeps the original save key. Other babies are saved as `{key}.slot2` to `{key}.slot8`, and the household manifest is `{key}.household`. Each key has a `.backup`.

Owned products are cached offline at `{key}.entitlements` (with a `.backup`, written from the first grant on). The **More rooms** product (`home.rooms2`) adds two rooms, for four; **The Big House** (`home.bighouse`) opens all eight. The cache is trusted at launch; only a definitive refund or revocation removes a product, and a network error never does. A cache that can't be read and has no readable backup counts as unknown, not as owning nothing: every existing baby stays awake until a store answers. Release phone builds sell through Google Play or the App Store. Web, Editor and Development builds have no store and offer a playtest toggle for the extra rooms instead (or a pretend store with `?store=pay`, see Practice store below), and a Web preview URL can grant products with `?ent=home.rooms2`. Release builds ignore playtest grants left in the cache by a test build. Which companions rest is computed at runtime and never written into a save.

| Step | Expected result |
| --- | --- |
| Open a build that already has a baby | The nursery opens straight to that baby with no new onboarding. Stats, look and decor are unchanged, and a house button appears at the left of the name plate. |
| Select **Home** | One pet, large in its room, with a tag ("Fern · Hungry") whose dot is green while all is well. Swipe, tap an arrow or a face, and the next one comes. A tap on the pet or its tag opens its room. The faces start with the house (see The Big House) and end with **+** while a room is free. At the side, Hearts, Gate, Show and Family are quiet round pictures until something waits there. |
| Select **Adopt**, then **A baby**, enter a name and select **Start raising** | "Who's joining your home?" offers **A baby** and **A pet**. The baby's naming flow adopts a second newborn. The cross returns to Home without adopting. The first baby's save is untouched. |
| Look at the nursery after the second adoption | The room shows the new baby's own look, decor and stats. The other baby's face stands at the right of the care sheet's title. |
| Tap that face | The nursery switches to the other baby's state, look and decor in one tap. Switching does not advance time or change needs. |
| Open **Home** with two babies | Both stand side by side in one picture, and a calm "Your home is full" row replaces **Room for one more**, with a small **More rooms** button. No purchase prompt appears in any care flow. |
| Select **More rooms** or the lock on Home | A "For grown-ups" check asks you to type a number written in words using digits. A wrong answer draws a new number with no hint; the cross returns to Home. Each opening draws a number different from the last one shown. |
| Pass the gate from **More rooms** on a release phone build | The grown-ups' shop opens at **Rooms**, with the store's own prices. |
| Pass the gate from **More rooms** in a Web, Editor or Development build | The Playtest unlocks panel opens. **Add 2 test rooms** raises the home to four rooms, Grown-ups says "Playtest unlocks are on." The grant survives a reload. Any playtest grant, including one from a `?ent=` URL flag such as `?ent=helper.set`, shows there too. |
| Pass the check from the lock in a Web, Editor or Development build and switch on **Developer mode** ("Everything open, and Next day") | Every product this build knows is granted as a playtest grant (the two extra rooms, the helpers, every premium breed and breed pack) and earned breeds count as earned, so the breed picker offers every breed whose art ships. **Next day** appears on every room's Grow tab. Home shows a "Developer mode" chip. It survives a reload, and opening the preview with `?dev=1` (for example `/nursery/?dev=1`) turns it on too. Saved progress toward earned breeds is not changed. Switching it off removes the grants (companions beyond the free rooms rest, as after a refund) and locks return. Release device builds don't show the switch. |
| Adopt a third baby, then select **Remove test rooms** | This works like a refund. Babies beyond the first two in Home order have a pale face with a Moon. Their saves are not written and their needs do not change. Tapping one asks who should rest instead. A resting baby cannot be opened, switched to or said goodbye to, and the nursery opens an awake baby instead. |
| Tap a pale face, then pick who rests instead | The two babies swap places in Home order. The one going to rest keeps its time up to now; the woken one catches up with one normal, capped advance. The choice survives a reload. |
| With a baby resting, select **Say goodbye** on an awake baby and **Continue** | The confirmation says the room goes to the first resting baby, who wakes up. Confirming wakes that baby; Home stays full and **Adopt** does not return. **Keep** changes nothing. |
| Add the test rooms again | Everyone wakes. Each woken baby gets one normal, capped advance, the same as after any absence: needs drop by no more than the usual cap, while age counts the whole rest, so a long rest can bring milestones that are celebrated on waking. Home order is kept. |
| Damage `{key}.entitlements` (and its backup) while four babies live at home, then reload | Nobody rests and nothing is lost. The home holds the babies it has and offers no new room. |
| Pass the check from the lock and select **Restore purchases** | "Your purchases are up to date." Nothing owned changes. |
| Leave a baby off screen until a milestone age, then open their room | The milestone is announced once, the first time the room opens. |
| Let a baby who is off screen get very hungry or tired | A dot appears on the **Home** button. |
| Close and reopen | The last active baby opens, and both babies keep their own progress. |
| With a pet on Home: the lock → the check → **Say goodbye to …** → **Continue** → **Say goodbye** | Two confirmations are needed. The slot is freed, **+** returns, and **Keepsakes** at the end of the Fame page keeps their picture, name and dates. **Keep** at either step changes nothing. |
| Corrupt one slot's save in storage and reopen | Home shows "Couldn't open this save" for that slot. The slot still counts toward the limit and is never reused or deleted. |
| Open the Web build in two tabs | Each tab overwrites the other's saves. Test with one tab at a time. |

### The Big House

Open with `?ent=home.bighouse`, or add it in **Grown-ups' shop → Rooms → The Big House**. It opens all eight places at home.

| Step | Expected result |
| --- | --- |
| Open **Home** without the Big House | The house, first in the row of faces, has a small lock. A tap leads through the grown-ups' check to the shop's Home shelf, where the Big House is. In developer mode it is open. |
| Add it and open **Home** | The lock is gone, and a tap on the house opens the big room. Hats and crowns are on there too. With helpers on, the feeder, the ball launcher and the tidy robot stand along the wall. |
| Select it with no pet but a fish or a baby | The room is empty: "Lots of room, and nobody here yet!" and **Adopt a pet**, which opens "Which pet?". |
| Select it with up to six pets | One wide room; swipe sideways for the sunny window and the reading corner. Cats and dogs walk, sit and lie down; hamsters stay in their cage; rabbits sit. A thought shows over anyone who needs food, play or sleep, and that button is yellow. Resting pets, pets on a trip and fish are not there. |
| Tap a pet | Its own room opens. |
| Select **Dinner** | Everyone comes to a bowl of their own and eats. Whoever is still full says hello and is not overfed. |
| Select **Play** | A red ball: dogs carry it back, cats bat it, and the others watch. |
| Select **Nap** | The light goes down and everyone curls up in one bed. **Nap** again, or another call, wakes them; they wake by themselves after a minute. |
| Select **Photo** | Everyone lines up on the rug, in another order each time; the camera counts 3, 2, 1 and the print comes out. About one in three has someone who blinks or falls asleep, never more than two in a row. All six with open eyes make a golden photo. |
| Select **Again**, **Keep**, or the cross | Again takes another; Keep hangs the print under the stars (the first three a day bring stars and count for "Take a photo"); the cross throws it away. |
| Select the small print | The kept photos, the newest first, with arrows to leaf through them (24 at most). Pets that left stay on theirs. |
| Select **Friends** | "Who plays together?" and everyone's face. The first tap picks one and shows its hearts with each of the others; the second starts a playdate: the two meet on the rug, play, race and sit down together while the others watch, and their hearts fill. A tap on a pet in the room picks it too. |
| Open **Friends** again | The two that played have a moon and wait for tomorrow; the badge says how many playdates are left today, then the time until tomorrow. Pets that are not well rest. |
| Select **Dinner**, **Play** and **Nap** for the first time in a day | Each brings two pets closer: three hearts show over them afterwards. |
| Fill a first and a second heart | "Goldie and Oyen are friends now!", then "good friends". From then on they meet by themselves, and race once they are good friends. |
| Fill the third heart | A photo of the two on pink paper, "Best friends!", with a name for the pair. It is among the family photos, and the two nap side by side. |
| Open with `?ent=home.bighouse&friends=fast` | Friendships do not wait for tomorrow: eleven playdates make best friends. |
| Turn the network off and open it | Pets stand in their places as still pictures; every button works. |
| Remove it in the shop while more little ones live at home than there are free rooms | Those beyond the free rooms rest on **Home**, safe and sound. |

### Practice store

Open a Web preview with `?shop=1&store=pay`. The shop opens at once and sells from a pretend store. Prices are in ringgit, so a planned dollar price that slipped through shows at once. No money is involved.

| Step | Expected result |
| --- | --- |
| Look at the cards as the shop opens | Prices say "…" for a second, then "RM …". The Helper set and the packs wear "Save …%". |
| Open an item and select its button | The button says it is waiting for the store. Two seconds later the item is **Yours** and works in the game. |
| Start a plan, then open it again | It is **Active**, with **Manage plan**. |
| Open the **Helper set** while a single helper plan runs | A line says that plan is still paid for and should be stopped. |
| Reload | Everything bought is still owned. |
| Use `?store=wait` | The sheet says a grown-up has to approve it. About ten seconds later it arrives by itself, also on another page. |
| Use `?store=cancel`, `?store=fail` | Nothing is owned, no scolding, and the button can be used again. |
| Use `?store=offline` | Prices stay "…", the page says the store can't be reached, and everything already owned still works. |

## Cats (P1)

A household holds babies and pets together, two for free (babies and pets combined). A pet never takes slot 1, the original baby key, so an older build never reads a pet. A cat is saved as a `<pet version="2">` record (with its care records, see [Cats: care slice 7](#cats-care-slice-7)) in `{key}.slot2` to `{key}.slot8`. The manifest records each companion's kind and, per species, the care days and the best Bond and growth any pet has reached, which unlock earned breeds for good. A household with no pet data still writes the same v1 manifest as before; once a pet exists it is v2, which older household builds leave untouched. The cat art is placeholder art (`tools/pets`).

| Step | Expected result |
| --- | --- |
| Open a fresh install (or a new `?key`) | "Who's joining your home?" offers **A baby** and **A pet** cards. |
| Select **A pet** | The cat appears in the room. Every species can be chosen: Cat, Dog, Rabbit, Hamster and Fish (see [Hamsters (P2)](#hamsters-p2), [Dogs (P3)](#dogs-p3), [Fish (P4)](#fish-p4) and [Rabbits (P5)](#rabbits-p5)), each "Here now". **Back** returns to the choice. |
| Select **Cat** and try the breeds | Every breed tap updates the cat in the room. Domestic shorthair is free. Tabby, Tuxedo, Siamese and Calico say **Locked** and how to earn them; Bengal, British shorthair and Russian blue say **Premium** and that nothing is sold in this build. A locked breed can be previewed but **Choose a name** stays disabled. Coats and the collar color update the preview. |
| Name the cat and select **Welcome home** | The cat's room opens: the name plate shows the name, "Day 1 · Kitten" and its Paw Power, and the care sheet has one tile per care verb, each with the bar of the need it fills (Fullness, Energy, Comfort, Clean). Slot 1 stays empty. |
| Try **Feed**, **Pet**, **Wand play**, **Brush** and **Nap** | Each changes the bars and plays out without words: the cat reacts, the care's prop (a bowl, a toy, a brush) appears beside it and hearts float up. The bubble only speaks for news or a refusal. **Nap** curls the cat into its rest pose for a moment; a sleepy cat (Energy below 30) rests until it has napped. |
| Give the cat 2 meals, petting or play, and a nap in one day | The cue line says it was a full day of care and announces **Tabby** as a new breed to adopt. Reaching Bond 40 (a few days of care: Bond gains are capped at 12 a day) unlocks the **Tuxedo**, raising a cat to Grown unlocks the **Siamese**, and a 7-day care rhythm unlocks the **Calico**. Unlocks survive a goodbye and a reload. |
| Select **Next day** seven times | On the way the kitten pounces, climbs and makes its high jump (each announced once and kept in the journal), then grows up: the day line says "Grown cat", the Grown poses replace the kitten's, and the room says the cat is all grown up, once. |
| Open **Home** | The cat is there, large in its own room, with its name and a word for how it is, and moves about as it does inside. |
| Adopt a baby beside the cat, then switch | The face beside the sheet's title moves between the baby's nursery and the cat's room in one tap. Both advance on launch and resume, whichever is on screen. |
| Remove the playtest rooms with a cat third in Home order | The cat rests like a baby: a quiet card, no decay, no writes, and a read-only pet journal. |
| Say goodbye to the cat | **Keepsakes** at the end of the Fame page shows its face and names the species, for example "Pip (cat, Nov 24 – Nov 24)". |
| Grant a premium breed with `?ent=breed.cat.bengal` | The Bengal tile says **Owned** and can be adopted. Ragdoll, Maine Coon and Sphynx are not listed until their art ships. |

## Cats: care slice 7

Care slice 7 of [care and growth](care-and-growth.md): a cat keeps the baby's care systems through its care profile. Its routine has two meals (Morning 07:00 to 10:00, late until 12:00; Evening 18:00 to 20:30, late until 21:30), a **Play** window (15:00 to 18:00, late until 19:00; the Home preset 12:00 to 15:00) answered by **Wand play**, the evening **Nap** (19:30 to 21:30) and a daily **Brush** (the wash window). The first day is excused. The quickest way to see each state is a Web, Editor or Development build with **Developer mode** on (the lock on Home, or `?dev=1`) and the cat's **Next day**. A preview day passes no real time: it ages the cat a day and drains its needs for up to 8 awake hours, and no routine window passes, so the states that need a window to close (a missed meal, the scratched rug, the setback) need the real clock (or the computer's clock moved forward, which counts as an absence).

| Step | Expected result |
| --- | --- |
| Adopt a cat | **Grow → Routine** shows **Breakfast, Play, Dinner, Nap, Brush**. The Care tab has the verbs that fill its needs, Play has petting, the wand, **Walk**, **Photo** and the Arcade (**Wish** is on the main menu), and Grow has **Growth**, **Routine**, **Tricks** and **Upgrades**. |
| On a later day, feed between 07:00 and 10:00 (or 18:00 and 20:30) | "crunches happily, right on time" and Breakfast in Routine gets its green tick. After 10:00 it is "a little late"; a meal missed by 12:00 makes the cat **Restless** ("meowing for a missed meal. A meal will help.") and costs a little Bond. |
| Feed twice in a row | The second is "too full and leaves most of it": Comfort and Clean drop a little and it is not a meal. |
| Wand play between 15:00 and 18:00 | "Playtime!" and Play in Routine is done. Petting is together time but not play; a play window missed by 19:00 lowers the CareScore (it is never owed). |
| Select **Next day** twice without feeding, then tap **Pet** (or wait for the minute refresh) | Fullness falls below 35: the cat droops and moves slowly, and a restless line shows in the bubble. Left restless for 2 hours, or with a need below 15, the cat turns **Grumpy**: it swats the wand away (three quick swats, sitting down). Two meals, then **Pet**, calm it. Answering within 30 minutes of it starting gives Bond +5. |
| Miss the evening brush (real time past 21:30) | "scratched the rug. A good brush settles them and tidies up." Each scratched rug cuts comfort gains by 5%, at most three; **Brush** tidies it. |
| Select **Next day** four times with no care | Once Health is below 50 the next tap makes the cat **Under the weather** (yellow chip) with a sniffle bubble above its head, and a **Vet** (Free visit) tile joins the tiles. |
| Stay 15 minutes with Health below 30 (keep tapping or keep the tab in front) | **Sick — needs the vet**: the cat rests in its rest pose with a thermometer bubble. **Wand play** and **Brush** are gently refused ("feels too poorly for that and stays curled up"); Feed, Pet and Nap still work. |
| Tap **Vet**, then **Visit Dr. Rosa** | "Dr. Rosa, the vet" sheet: "Dr. Rosa listens, checks a temperature and says Pip needs rest and medicine." Health +15, **Recovering · medicine 0 of 2** and a medicine bottle in the bubble. The **Medicine** tile works in a meal window (breakfast or dinner), once per meal; two doses in two meals say "Well again!". |
| Select **Next day** with care before each tap (two feeds that were not too full, wand play, petting, a brush and a nap) | The kitten pounces around day 2 or 3, climbs around day 4 and makes its high jump around day 5 or 6 (always by day 7, when it grows up); each is announced once. With no care it is later, never past 1.4x. **Growth** shows the path **Pounce**, **Climb**, **High jump** (the next with "~2 days"), the Rhythm, Bond and **Trust** cards (a paw; "New", "Growing", "Settled" or "Wary"), the chips and the **Journal** tile. |
| Keep the care going for three **Next day** taps | The rhythm reads 3 days: "3 cared-for days in a row! Pip's journal has a new sticker." **Stickers** in the journal shows it (pets earn stickers, not outfits). |
| Tap **Photo** after a care action | "Click! A photo of Pip playing is in the journal." Three a day; the journal draws each photo from the cat's pose (the rest pose for a nap or a poorly day, the Grown pose from day 8). |
| Miss three meals in a row while in the room (real time) | The newest skill goes shy: "feels a little shy about pouncing and naps instead of playing", and **Wand play** shows a quiet rest instead of the pounce. Two on-time meals and two pets in one day bring it back: "pouncing again!" and a hard day in the journal. |
| Open **Routine** and choose **3 days** away | The cat is fine while you're away (a neighbour pops in); windows are covered, needs stay steady and nothing costs Bond. Any care, or **We're back**, ends it. |
| Leave the cat alone for more than 36 hours | On return: "Welcome back! A neighbour popped in to check on Pip while you were away." |
| Open **Home** | The name tag reads "Restless", "Grumpy", "Unwell", "Poorly", "On the mend" or "Shy today" (or the need that is low, such as "Hungry"); a missed meal still unanswered, a grumpy or a sick cat lights the dot on a room's Home button. |
| Reopen a cat saved before this build | The cat opens as it was (stage, Bond, look, meters), with the milestones its age passed; the first refresh excuses the whole gap and the record becomes `<pet version="2">`. |

## Hamsters (P2)

The hamster is the second species on the care profile mechanism, with placeholder art (`tools/pets`). It is nocturnal and kind about it: it naps through school hours on its own, eats once (dinner, 17:00 to 20:30, late until 21:30), has its **Wheel** time in the evening (17:00 to 20:00, late until 21:00) and a daily **Fluff bedding** tidy (07:00 to 20:30). It lives in a modest habitat (a wire dome, tray, bedding, wheel, tunnel and seed bowl) in the shared pet room. The quickest way to see everything is a Web, Editor or Development build with **Developer mode** on (the lock on Home, or `?dev=1`, for example `/nursery/?dev=1`) and the hamster's **Next day**. A preview day passes no real time: it ages the hamster a day and drains its needs for up to 8 awake hours, and no window passes, so the day nap, a missed dinner and messy bedding need the real clock (or the computer's clock moved: try 10:00 for the nap and 17:30 for the evening).

| Step | Expected result |
| --- | --- |
| **A pet** → **Hamster** | "Here now" on the tile; the species note says hamsters nap all day and wake up in the evening. The breed picker lists all seven: **Syrian golden** (free), **Winter white** and **Roborovski** (Locked: "a full care day for a hamster: dinner, and wheel time or a gentle hold", then Bond 40), **Teddy bear**, **Panda**, **Sapphire** and **Campbells** (Premium; with Developer mode every one is open). Each tap updates the hamster in its cage; coats recolour it (Panda patches, the dwarf breeds' dorsal stripe, the Roborovski's brow spots, the Teddy bear's long coat). |
| Name it and **Welcome home** | "Day 1 · Hamster pup". Its needs are Fullness, Energy, Bedding and Exercise, each a bar on a tile; Routine shows **Day nap, Wheel, Dinner, Bedding**; the tiles are **Dinner** (the bowl), **Wheel**, **Fluff bedding**, **Gentle hold**, **Nap**, **Photo**. |
| Between 07:00 and 16:00 | The hamster is curled up asleep with z's drifting up, **Day nap** in Routine reads "Napping", and Home says "Napping" with a green dot. Any care wakes it gently: **Wheel** says "… wakes with a big yawn and a stretch, blinks at you and is ready to play!" and it runs (the evening wheel time still waits). It stays up for 45 minutes after the last care, then naps on. **Dinner** by day stashes the food in the cheek pouches (not dinner yet). A whole school day left alone passes with nothing missed and no Bond lost; the nap brings Energy back to full. |
| From 17:00 | **Dinner**: "Dinner time! … stuffs the cheek pouches full", on time; **Wheel**: "Wheel time! … runs and runs"; **Fluff bedding**: "Fresh, fluffy bedding!". Dinner and wheel time or a hold make a full care day and unlock the **Winter white**. A second dinner is overfeeding: the extra goes "into the cheek pouches and the bedding" (Exercise and Bedding dip a little). |
| Miss dinner (real time past 21:30) | **Fidgety**: "sniffing the empty bowl after a missed dinner. Some food will help." Low Exercise also makes it fidgety ("scrabbling to run"): the wheel or a gentle hold settles it, even by day (a fidgety hamster is awake). Left fidgety, or with a need below 15, it turns **Grumpy** and turns away from the wheel; dinner, then a gentle hold, calms it. |
| Miss the bedding tidy | "…bedding is a bit messy. Fluffing it up makes the nest cosy again." |
| **Next day** with care before each tap | Its first spin on the wheel around day 2 (always by 2.8), the tunnel around day 4, and hand-tame around day 6 (after it grows up on day 5; always by 8.4), each announced once and kept in the journal ("First spin on the wheel", "Through the tunnel", "Hand-tame"). **Growth** shows the path **Wheel**, **Tunnel**, **Hand-tame**. |
| Make it poorly (several **Next day** taps with no care) | Under the weather, then sick while present: it rests "curled up in the nest"; **Vet** → Dr. Rosa "listens with a tiny stethoscope"; **Medicine** goes with dinner, one dose on two evenings. |
| **Routine** → Away, or leave it 36 hours | As for the cat: covered windows and a neighbour who pops in. |
| Helpers (Grown-ups → Helpers → Add test helpers, or Developer mode) | A seed dispenser (it keeps itself filled), a spare wheel and a self-cleaning litter corner hold Fullness, Exercise and Bedding at their floors; they never count as care. |
| **Decor** in its room | A tiny bow between the ears, in any open colour. |

## Dogs (P3)

The dog is the third species on the care profile mechanism, with placeholder art (`tools/pets`). It eats twice (breakfast 07:00 to 10:00, late until 12:00; dinner 18:00 to 20:30, late until 21:30) and goes for two walks: a **morning walk** (07:00 to 09:00, late until 10:00) that is a bonus, never a duty (if school gets in the way it closes as "Free" and nothing is missed, owed or lost), and an **evening walk** after school (15:30 to 19:00, late until 20:00) that keeps the day. **Rest** in the basket is its bedtime (19:30 to 21:30) and the daily **Brush** its wash. The wake time moves the morning walk and breakfast together. The quickest way to see everything is a Web, Editor or Development build with **Developer mode** on (the lock on Home, or `?dev=1`, for example `/nursery/?dev=1`) and the dog's **Next day**. A preview day passes no real time: it ages the dog a day and drains its needs for up to 8 awake hours, and no window passes, so a missed walk, a missed meal, the chewed slipper and the reunion welcome need the real clock (or the computer's clock moved forward: try 07:30 for the morning walk, 16:00 for the evening one, and two days ahead for the biggest welcome).

| Step | Expected result |
| --- | --- |
| **A pet** → **Dog** | "Here now" on the tile; the species note says dogs love a walk after school. The breed picker lists twelve: **Mixed breed** (free); **Golden**, **Beagle** and **Shiba** (Locked: "a full care day for a dog: 2 meals, a walk or fetch, and an evening rest", then Bond 40, then raising a dog to Grown); **Corgi**, **Poodle**, **Husky**, **Samoyed**, **Pomeranian**, **Dalmatian** and **Border collie** (Premium; with Developer mode every one is open, or grant one with `?ent=breed.dog.corgi` or all with `?ent=breedpack.dog`); and **Dachshund** (**Soon**: "Arriving soon. Its long, low body needs new art", never adoptable; the preview stays on the mixed breed). Each tap updates the dog in the room: the Corgi on its own short legs with big ears, the Beagle's saddle, the Dalmatian's spots, the Husky's mask and blue eyes, the Shiba's cream cheeks, the Poodle's curls, the Samoyed's and Pomeranian's ruff. |
| Name it and **Welcome home** | "Day 1 · Puppy". Its needs are Fullness, Energy, Exercise and Clean, each a bar on a tile; Routine shows **Walk, Breakfast, Walk, Dinner, Bed, Brush**; the tiles are **Feed**, **Walk**, **Fetch**, **Brush**, **Rest**, **Photo**. |
| On a later day, **Walk** between 07:00 and 09:00, then **Feed** | "A morning walk! … sniffs every lamppost and trots home happy" and "crunches happily, right on time". Without a morning walk the slot reads **Free** after 10:00: the evening walk keeps the day. |
| **Walk** between 15:30 and 19:00 | "Walkies! …" and the second Walk in Routine is done. **Fetch** is a game, never a walk: it doesn't answer a walk window. An evening walk missed by 20:00 lowers the CareScore (never owed). No walks at all: within about a day the dog is **Restless**, "nose at the door. A walk will help."; a walk settles it (Bond +5 when answered within 30 minutes). Grumpy, it turns away from the ball; a meal, then a walk, calms it. |
| **Fetch** a few times | "races after the ball and brings it back!" A fourth game in 6 hours is one too many ("a little bored"). Tricks come from training (**Grow → Tricks**, see [Tricks and profiles](#tricks-and-profiles-rescue--raise-part-1)). **Growth** has a chip with what it knows ("Girl · Sit, Paw", or "Girl · no tricks yet"). |
| Feed twice in a row | The second is overfeeding: "flops down for a sleepy belly-up rest" (Exercise and Clean dip a little). |
| Miss the brush (real time past 21:30) | "…has been chewing a slipper. A good brush settles them, and the slipper goes back in the cupboard." |
| Leave the dog (Home, then reopen its card, or reload) | The welcome grows with the time since your last care: after 2 hours "…'s tail is wagging so fast! Welcome home." with a small bounce; after 16 hours "Zoomies! … races round the room, so happy you're here."; after two days or more "The biggest welcome ever! … wiggles, bounces and leans in for a cuddle." with three or four big bounces. It plays once per return; any care ends it. It never says how long you were gone. |
| **Routine** → Away for 3 days, then come back | "A neighbour pops in to walk …": both walks and both meals are covered, needs stay steady, nothing costs Bond. On return the biggest welcome adds "The neighbour says … was a very good dog on every walk." |
| **Next day** with care before each tap | Its first fetch around day 3 ("Fetch!", always by 4.2), walking nicely on the lead around day 6 and agility around day 9 (always by 12.6), each announced once and kept in the journal ("First fetch", "Walking nicely on the lead", "Agility star"); it grows up on day 10 ("Grown dog"). **Growth** shows the path **Fetch**, **Lead walk**, **Agility**. |
| Make it poorly (several **Next day** taps with no care) | Under the weather, then sick while present: it rests in the basket; **Fetch** and **Brush** are gently refused, but a **Walk** is "a slow sniff round the garden". **Vet** → Dr. Rosa; **Medicine** goes with breakfast and dinner, two doses in two meals. |
| Helpers (Grown-ups → Helpers → Add test helpers, or Developer mode) | An auto-feeder (it keeps itself filled), a ball launcher and a doggy door with a paw mat hold Fullness, Exercise and Clean at their floors; they never count as care, and nothing ever walks the dog: "Walks still need you." |
| **Style → Clothes** in its room | A collar, a bandana or a bow, in any open colour (dog wear is free). |

## Fish (P4)

The fish is the fourth species on the care profile mechanism, with procedural placeholder art (`tools/pets/fish.py` and `tank.py`), and the lowest-effort one: **one visit after school keeps its whole day**. Its one **Sprinkle food** is on time any time from 07:00 to 20:00 (late until 21:30), **glass time** (the **Follow finger** tile) from 15:00 to 20:00 (late until 21:00), **Lights off** from 19:30 to 21:30 (late until 22:30), and the daily **Wipe glass** any time until 20:00. A **hello** at the glass before school (07:00 to 09:00) is a bonus, never a duty: if school gets in the way it closes as "Free". A **Water change** about once a week keeps the water fresh; it has no window. The fish lives in a tank in the pet room. The quickest way to see everything is a Web, Editor or Development build with **Developer mode** on (the lock on Home, or `?dev=1`, for example `/nursery/?dev=1`) and the fish's **Next day**. A preview day passes no real time: it ages the fish a day and drains its needs for up to 8 awake hours, and no window passes, so a missed sprinkle, cloudy water from a missed wipe and the hello at the glass need the real clock (or the computer's clock moved forward: try 07:30 for the hello, 16:00 for glass time, 20:00 for lights off, and a day ahead for the hello at the glass).

| Step | Expected result |
| --- | --- |
| **A pet** → **Fish** | "Here now" on the tile; the species note says a fish needs one visit a day. The breed picker lists eight: **Goldfish** (free); **Guppy** and **Betta** (Locked: "a full care day for a fish: a sprinkle of food, glass time and lights off", then Bond 40); **Neon tetra school**, **Angelfish**, **Koi**, **Clownfish** and **Discus** (Premium; with Developer mode every one is open, or grant one with `?ent=breed.fish.koi` or all with `?ent=breedpack.fish`). Each tap updates the fish in its tank: the Guppy's spotted fan tail, the Betta's flowing veil, the Angelfish's tall fins and bars, the Koi's patches and barbels, the Clownfish's white bands, the Discus's tall round disc, and the Neon tetra school's four little fish with their neon stripe and red. |
| Name it and **Welcome home** | "Day 1 · Little fish". Its needs are Fullness, Energy, Calm and Water, each a bar on a tile; Routine shows **Hello, Food, Glass time, Lights off, Wipe**; the tiles are **Sprinkle food**, **Follow finger**, **Wipe glass**, **Water change**, **Lights off**, **Photo**. The fish floats in its tank with a gentle bob and drift. |
| Leave it and come back after two hours or more (Home, then its card, or reload) | "… swims straight to the glass to say hello!" and the fish swims up to the glass. It plays once per return; any care ends it; it never says how long you were gone. A sleepy or poorly fish rests instead. |
| **Follow finger** between 07:00 and 09:00, then **Sprinkle food** | "Good morning! … darts to the glass and wiggles hello." and "A sprinkle of flakes! … zips up to the surface and gobbles every one." Without the hello, the slot reads **Free** after 10:00. |
| **Sprinkle food** again | "… is full and ignores the extra flakes. They cloud the water a little." (Water dips by 8; nothing else). |
| From 15:00: **Follow finger**, **Wipe glass**, **Water change**; from 19:30: **Lights off** | "Glass time! … follows your finger up, down and round in a loop." **Wipe glass** opens a pane with three smudges: tap or swipe across them and **Done**, or **Quick wipe** in one tap: "Squeak, squeak! The glass is sparkly clean". "Fresh, clear water! … swims a happy loop through it." "Lights off. … drifts down among the plants…": the fish sinks to rest by the pebbles. That one visit is a full care day and unlocks the **Guppy**. |
| Miss the wipe (real time past 21:30) | "The water is a little cloudy. A wipe of the glass clears it…": a milky haze over the tank, a little more for each missed wipe (at most three); a wipe or a water change clears it. |
| Skip water changes for a week or more (several real days, or **Next day** with care) | The **Water** bar drifts down and the haze grows as it falls below 60; after more than a week the fish is **Skittish**: "The water is getting cloudy: a water change will help." One **Water change** settles it. |
| Miss the sprinkle (real time past 21:30) | **Skittish**: "nosing at the surface after a missed sprinkle. Some food will help." Left skittish, or with a need below 15, it turns **Sulky**, hiding behind the plant and not following a finger; a sprinkle, then a water change, settles it. |
| **Next day** with care before each tap | Its first dart to the glass around day 1.5 (always by 2.1), following your finger around day 3 and swimming through the hoop around day 4.5 (always by 6.3), each announced once and kept in the journal ("Darted to the glass", "Followed your finger", "Through the hoop"); it grows up on day 5 ("Grown fish"). **Growth** shows the path **Hello**, **Follow**, **Hoop**. |
| Make it poorly (several **Next day** taps with no care) | Under the weather, then sick while present: it rests "quietly by the plants"; **Follow finger** and **Wipe glass** are gently refused, but food, a **Water change** ("rests a little easier") and **Lights off** are always fine. **Vet** → Dr. Rosa, "who knows all about fish"; **Medicine** goes with the day's food, one dose on two days. |
| **Routine** → Away, or leave it 36 hours | A neighbour pops in to sprinkle the food: windows are covered and needs stay steady; on return the fish swims to the glass. |
| Helpers (Grown-ups → Helpers → Add test helpers, or Developer mode) | An auto feeder (it keeps itself filled), a bubbler and a filter hold Fullness, Calm and Water at their floors; they never count as care, nothing is glass time ("Glass time still needs you."), and the filter stops at 70, so a water change stays hands-on. |
| **Decor** in its room | A little pastel **Tank castle** on the pebbles behind the fish (free), or none. |

## Rabbits (P5)

The rabbit is the fifth species on the care profile mechanism, with procedural placeholder art (`tools/pets/rabbit.py` and `hutch.py`), and a crepuscular one: lively at dawn and dusk, dozing through the middle of the day. **Greens** are on time from 07:00 to 10:00 (breakfast, late until 12:00) and from 17:30 to 20:30 (dinner, late until 21:30), **Floor time** after school from 15:00 to 19:00 (late until 20:00), and the daily **Litter** tidy any time until 20:30. A **dawn floor time** before school (07:00 to 09:00) is a bonus, never a duty: if school gets in the way it closes as "Free". The **midday doze** (10:00 to 15:00) asks nothing. **Hay** has no window: keep the rack filled once or twice a day. **Groom** is together time that comforts. The rabbit lives in a pen with a hutch, a hay rack and a litter tray. The quickest way to see everything is a Web, Editor or Development build with **Developer mode** on (the lock on Home, or `?dev=1`) and the rabbit's **Next day** (a preview day passes no real time: it ages the rabbit a day and drains its needs for up to 8 awake hours, and no window passes); the dawn floor time, the doze and scattered hay need the real clock (or the computer's clock moved: try 07:30, 12:00, 16:00 and 18:00).

| Step | Expected result |
| --- | --- |
| **A pet** → **Rabbit** | "Here now" on the tile; the species note says rabbits love floor time at dawn and dusk. The breed picker lists eight in two rows: **Dutch** (free); **Netherland dwarf** and **Holland lop** (Locked: "a full care day for a rabbit: greens and hay, and floor time or a groom", then Bond 40); **Lionhead**, **Angora**, **Rex**, **Flemish giant** and **Harlequin** (Premium; with Developer mode every one is open, or grant one with `?ent=breed.rabbit.rex` or all with `?ent=breedpack.rabbit`). Each tap updates the rabbit in its pen: the Dutch's white blaze and front, the Netherland dwarf's short ears, the Holland lop's lop ears, the Lionhead's mane, the Angora's fluff and tufted ears, the Harlequin's half face and bands, and the Flemish giant drawn larger. |
| Name it and **Welcome home** | "Day 1 · Bunny". Its needs are Hay, Fullness, Litter and Comfort, each a bar on a tile; Routine shows **Dawn hop, Breakfast, Doze, Floor time, Dinner, Litter**; the tiles are **Hay**, **Greens**, **Groom**, **Floor time**, **Litter** and **Photo**. The routine summary fits two lines: "… is settled. Greens twice, floor time, hay, a groom and the litter keep the routine." |
| **Floor time** between 07:00 and 09:00, then **Greens** and **Hay** | "Floor time at dawn! … hops over and sniffs your hands. Sitting on the floor builds trust fast." (Bond +4), "Fresh greens! …" and "A full hay rack! …". Without the dawn floor time, the slot reads **Free** after 10:00. |
| Between 10:00 and 15:00 | The rabbit dozes in its rest pose (" · Dozing"); Any care wakes it gently: **Floor time**: "… wakes from a doze with a big stretch and hops over, ready for you!" and the floor time goes ahead (after-school floor time still waits). It stays up for 45 minutes after the last care. |
| **Greens** again soon after a meal | "… is too full, nibbles one leaf and flops down. Hay is always fine; greens again at the next meal." **Hay** never says that. |
| From 15:00: **Floor time**, **Groom**, **Litter**; from 17:30: **Greens** | "Floor time! … hops over and nudges your knee." "A gentle groom. … grinds their teeth softly: a happy bunny purr." "A fresh tray and a tidy pen!" Breakfast, dinner and floor time (or a groom) are a full care day and unlock the **Netherland dwarf**. |
| **Next day** with care, then **Floor time** with a happy rabbit | Its first binky around day 2 ("a first binky! Pure bunny joy"), a hop circuit around day 3.5 and the flop of trust around day 5 (always by day 7), each announced once and kept in the journal ("First binky", "Hop circuit", "Flop of trust"); it grows up on day 7 ("Grown rabbit"). After its first binky, floor time with a content, well rabbit whose bars are all above half ends in **binkies**: one jump with a twist, two at Trusting, three as best friends, after a happy lap of the pen once it has its hop circuit ("… races a happy lap round the room, then does three binkies in a row!"). They are display only and never about time away. |
| Miss the litter (real time past 21:30) | "There's hay scattered all over the pen…": loose hay fades in over the pen floor, more for each missed tidy (at most three); a **Litter** tidy sweeps it up (a groom doesn't). |
| Leave the hay rack empty (no **Hay** for a day or so) | The **Hay** bar falls; the rabbit is **Twitchy**: "The hay rack is nearly empty: fresh hay will help." **Hay** settles it. |
| Miss greens (real time past 21:30) | **Twitchy** after missed greens; left twitchy, or with a need below 15, it turns **Thumping**: it thumps a back foot and stays in the hutch instead of coming out for floor time; greens, then a gentle **Groom**, settle it. |
| Make it poorly (several **Next day** taps with no care) | Under the weather, then sick while present: it stays "tucked in the hutch"; **Floor time** and **Groom** are gently refused, but **Hay**, **Greens** and **Litter** are always fine. **Vet** → Dr. Rosa checks its teeth and tummy; **Medicine** goes with breakfast and dinner greens. |
| **Routine** → Away, or leave it 36 hours | A neighbour pops in with greens and hay: windows are covered and needs stay steady. |
| Helpers (Grown-ups → Helpers → Add test helpers, or Developer mode) | A pellet feeder (it keeps itself filled), a willow tunnel and a tray liner hold Fullness, Comfort and Litter at their floors; they never count as care, nothing is floor time and nothing fills the hay rack ("Floor time and hay still need you."). |
| **Style → Clothes** in its room | A collar, a bandana or a bow, in any open colour (rabbit wear is free). |

## Helpers (monetization M4)

Helpers are a safety net, not a carer ([monetization](monetization.md#helpers-built-in-m4)). For a baby they are the **Sitter**, who pops in; for a cat they are objects: an **auto-feeder**, a **ball launcher** and a **self-cleaning litter box**. They act only when a need falls to its floor (Fullness 45, Comfort 40, Clean 40), only within 24 hours of the last hands-on care, and never build Bond, the care rhythm, development, on-time credit or Health. Hamsters, dogs, fish and rabbits have their own objects (see [Hamsters (P2)](#hamsters-p2), [Dogs (P3)](#dogs-p3), [Fish (P4)](#fish-p4) and [Rabbits (P5)](#rabbits-p5)).

Nothing is sold in this build. To own them in a Web, Editor or Development build, use any of: **Developer mode** (the lock on Home, or `?dev=1`), the URL flag `?ent=helper.set` (or one helper: `?ent=helper.feeder`, `helper.play`, `helper.tidy`), or **Grown-ups → Helpers → Add test helpers**. Owned helpers are on by default.

| Step | Expected result |
| --- | --- |
| Before owning helpers, open the Routine sheet and look at the bars | Nothing about helpers anywhere: no marker, no row, no link. |
| Own the helpers, then open **Grown-ups → Helpers** (behind the check) | "Helpers keep things steady while you're busy. Only you can help Mia grow." and four rows with a switch: **Feeding**, **Play**, **Tidy** and **Rest**. Tapping one turns it off for the whole household (saved in the manifest); a helper you don't own reads **Not owned** and can't be tapped. In a build without the playtest toggle the panel says helpers are coming to the app stores later; it never shows a price or a buy button. |
| Back in the nursery, look at the bars on the tiles | Comfort (Soothe) and Clean (Wash) show a small dark dot on the bar at the helper's floor. Fullness (Feed) gets one while the feeder is on. |
| Open the Routine sheet | Under Away mode: the helpers line and one short line, such as "The Sitter pops in when you're busy." or, for a cat, "Helpers keep things steady while you're busy." Nothing to fill or stock: the plan keeps the feeder (or the Sitter's bottles) topped up to 6 before every catch-up. |
| Select **Next day** (within a day of your last care) | The bubble reads, for example, "While you were busy, the Sitter gave Mia 2 bottles and freshened them up. Mia missed you; a cuddle or story will help." What the helpers did always comes first and the attention line last; it stays until you care. Fullness ends held near the floor instead of falling, the stock drops by the bottles given, and **Growth → Journal** shows a muted "Day N · The Sitter popped in · 2 bottles · freshened up once" (a gear and "The helpers kept things steady" for a cat). The rhythm, Bond and the milestones move exactly as they would with no helpers. Each preview day starts the day's play and tidy count again. |
| Real time: feed breakfast, then leave the tab open (or come back) after lunch without feeding | When Fullness reaches 45 the Sitter gives a bottle (Fullness 70). Snack in Routine reads **Helper** instead of **Late**, the baby does not fuss for the meal, and when the window closes it is **Helped**: it stays out of the meal ring and isn't owed, but Bond takes the missed meal's -2 and the rhythm counts the day as one with a missed meal. A hands-on meal in the same window still counts on time. |
| Real time: let Comfort or Clean run down for a whole day | Play tops Comfort up to 58 and tidy restores Clean to 70, each at most three times a care day (counted from 04:00 local); after the third a need falls again until the next care day. Tidy never reaches 100 and never clears the scratched rug or the floor spots a missed wash leaves. |
| Real time: no hands-on care for more than 24 hours | The helpers stop at 24 hours after the last care, stock or not, and the needs fall as without them (the usual 8-hour cap still applies to an absence). The next care starts the window again. |
| Switch a helper off, or remove the test helpers | It stops at once; what it already did (needs, stock, journal days) stays. Removing them is the refund path. |
| Reopen a save from before this build | It opens with helpers off: no stock, nothing counted. Its records stay byte for byte (care v3, journal v1) until a helper acts; then the care record becomes v4 and the journal v2, which an older build leaves alone. |

The developer read-out (`BabySession.CareSummary`) adds "helpers stock N today feeds/plays/tidies" once a helper has been used.

## Looks and rooms (monetization M2b)

The first premium cosmetics ([monetization](monetization.md#looks-and-rooms-built-in-m2b)): two baby look packs, two room themes, a cat accessory pack and the Founder pack. They change only how things look; care, growth and Bond are untouched, and the looks earned with a care rhythm (Daisy clip, Midnight, Bucket hat) stay earned-only.

Nothing is sold in this build. To own them in a Web, Editor or Development build, use any of: **Developer mode** (the lock on Home, or `?dev=1`), **Grown-ups → Looks → Add**, or URL flags, one product or several separated by commas:

| Pack | URL flag | Where to see it |
| --- | --- | --- |
| Cozy knits | `?ent=look.cozy-knits` | **Style → Outfit**, tab **More**: Oatmeal, Berry, Moss, Fog; tab **Hat**: Pom-pom beanie |
| Garden party | `?ent=look.garden-party` | **Style → Outfit**, tab **More**: Rosebud, Marigold, Garden mint, Bluebell; tab **Hat**: Sun hat |
| Cloud nursery | `?ent=room.cloud-nursery` | **Style → Room** in the nursery or in a pet's room |
| Starlight | `?ent=room.starlight` | **Style → Room** in the nursery or in a pet's room |
| Cat bandanas & bows | `?ent=petwear.cat.bandanas-bows` | A cat's room → **Style → Room**: **Wears** (Bandana, Bow) and **Colour** (Butter, Lilac, Terracotta); the same two buttons on the adoption name page |
| Founder pack | `?ent=supporter.founder` | **Style → Outfit**, tab **More**: Fern & gold; **Style → Room**: Golden hour; Home: a **Founder** chip under the title |

For example `/nursery/?ent=look.cozy-knits,room.starlight`.

| Step | Expected result |
| --- | --- |
| Without any pack, open **Style → Outfit** and the tab **More** | Nine outfits with a small crown on their corner, then three that cost stars. The tab **Hat** shows the Pom-pom beanie and Sun hat with the crown too. Free and earned looks are unchanged (earned looks still show their days or **Earned**). While nothing on the open tab is chosen, the line above says what the baby is wearing. |
| Tap an item with a crown | The baby shows it as a preview and the sheet says "Part of the Cozy knits pack — a grown-up can get it in Grown-ups." Nothing is saved: the tick stays on the saved look, and closing Style puts the saved look back. There is no price, buy button or shop link anywhere outside Grown-ups. |
| Open **Decor** | Eight room cards: Sage and Peach (free), Cloud nursery and Starlight, Golden hour (Founder), and the storybook rooms (Rainy room, Orchard cottage, Tidepool studio). Locked cards wear a crown; tapping one shows it in the room with the calm line, and the saved card keeps **Selected**. |
| Open **Grown-ups → Looks & rooms** (behind the check) | Two tabs (**Baby looks**, **Rooms & pets**), three packs each with what is inside. A test build shows **Add** / **Remove**; a release build shows **Owned** for owned packs and says they are coming to the app stores. |
| Add a pack, then choose its items | The crowns disappear and the items save like free ones. In a pet's room **Room** sets one theme for every pet room, and **Clothes** shows what a cat can wear and its colours, saved at once. |
| Remove the pack (the refund path), or reload with the flag gone | The saved choice is kept (the tick stays on it) but the baby shows Sage and no hat, the room shows Sage, and a cat shows a Sage collar. Changing another part (say the hair) still works and keeps the saved premium ID. Adding the pack again shows the look again. |
| Reopen a save from before this build | Byte for byte the same: looks and rooms are content IDs in the existing appearance and decor fields; a pet room theme is a `<rooms pet-theme="N"/>` manifest element written only when it is not Sage. |

The included character is a prototype asset for checking animation and game feedback. Record short clips from the same camera for art reviews. Confirm mobile frame pacing and lifecycle separately on Android and iOS hardware.

## Room tabs and the star chip

| Step | Expected |
| --- | --- |
| Open a baby's room | At the top the house (Home), the name plate (name, day and stage, a heart with the health bar) and a yellow chip with a star and the stars (0). The sheet's first row has the words, with the other one's face at the right if there is one; under it one row of tiles (**Feed, Soothe, Rest, Wash**), each with its bar, over the tabs **Care · Play · Grow · Style**. |
| Tap **Play**, **Grow**, **Style** | The tab turns yellow and its tiles show. Play: Rattle, Teddy, Photo and Arcade (and Talk after First words). Grow: Growth, Routine and Upgrades (and Next day in Developer mode). Style: Outfit, Room and Shop. The sheet keeps its height. |
| Words that are longer than two lines | They end in "…" after a whole sentence, or, where the first is only a word or two, after as many words as fit. A tap shows them all, another folds them again. |
| Feed the baby | "+2 stars" toast; the chip's number goes up with a little pop. |
| Tap the star chip | **Today's goals**: the carer level with its bar, a picture, a bar and a count for each goal, and one line, "All three: 20 more stars", or once done "All done! New goals in …" counting to midnight. The cross goes back to the room, not Home. |
| A pet's room | The same top row and tabs, with the Paw Power on the name plate. Care holds the tile for each need (meals, brushing, trims, the vet); Play holds petting, walks, fetch, Photo, the Arcade and, but for a cat, **Wish**; Grow holds a dog's or cat's **Tricks** too; Style holds **Room** and **Shop**. |
| Home → the lock → the check | **Say goodbye to …** at the end, for the pet that is on Home. Not for one on a trip. |
| Home → **Adopt** → **A pet** | Each species tile shows its own young pet, not a paw. |

## Timers you can see

| Step | Expected |
| --- | --- |
| A baby's room, between meals | The **Feed** tile has a small white badge with the time to the next meal ("2h 10m"). When a meal window opens it turns green **Now**; past its time it is a pink **Late**. Feeding early still works. |
| **Play** tab | **Photo** shows "3 left", then "2 left"…; after the third photo a quiet badge counts to midnight. |
| A rabbit's or hamster's room, watching for half a minute | The pet moves about: its feet swing out on each step and it leans into the walk, while its head stays steady. Standing still, its chest rises and falls; a head tilt turns only the head, and the paws stay on the floor. Lying down, its belly rises and falls. |
| Stroke the pet, then tap it | Its eyes squint happily ("^ ^"), it squishes a little under your finger; a tap gives the same squint. A rabbit or hamster also leans its head into your hand and hops at a tap; a cat or dog sits still, upright, with its paws on the floor. |
| With a cat, tap it six times within a few seconds (a moment between taps), then tap it again; try it several times | It's a chance, tipped by Bond: most often (about 85% for a new cat, 70% once it trusts you, 55% for best friends) it gets cross and answers with its whole body, its ears back, its eyes narrow and its teeth showing. It starts with a swat, sitting down (three swats) or standing up (six), or, about 3 times in 10, with a bite (a high pounce, or a wiggle and a dash at you) and a red "Chomp!" as it lands. It ends sitting where it began and stays cross for about another second. A tap in that second gets the next move: sitting, standing, pouncing, dashing, and round again; a tap while it is still sitting down makes the next one follow on at once, so tapping on and on is one flowing string of moves. Otherwise it likes it: hearts, and it bats its yarn ball with you. Taps while its paws are flying do nothing. Care, or switching pets, stops the move at once, and after care it is friends again. |
| The same with other cats: every breed, a kitten and a grown cat, untrimmed, in a palette coat, with something on | It is the same cat that moves: its own drawn face, coat, fur length and what it wears. The change into the move and back out of it shows no jump, and its head stays clear of the top bar on a small phone. |
| Let a pet's Energy fall below 45 (but not under 30) | Its lids hang heavy, and every few seconds its head drops as it nods off, then lifts. |
| Play **Wand** or **Fetch** with a pet, or come back after a while away | Its eyes go wide with a big white sparkle in each while it plays or bounces to greet you. |
| Let a need run low until the pet is fussy (a thought bubble asks for it) | It frowns: lids slanting down toward the nose, brows drawn down. Answering the need clears it. |
| Let a need drop below 60 (playtest **Next day** or wait) | A thought bubble over the pet with the care's icon and a word under it: **Hungry**, **Sleepy**, **Lonely**, **Messy**, **Walk time**, **Hay, please** or **Cloudy water**. The matching tile turns yellow; when that tile is in another tab (a walk or play is in **Play**), that tab shows a pink dot. Below 30 the bubble turns pink and wobbles now and then, and the tile gets a "!" on its corner. A poorly pet's bubble reads **Poorly** with the doctor and opens the vet. Tapping the bubble does the care. |
| Let the pet's lowest bar fall under about 30, or leave it upset | Its lids droop toward the outer corners and its brows lift in the middle (sad). Care brings its eyes back. |
| Watch any drawn pet blink (Tabby, Hamster, Dutch rabbit, Panda hamster) | The closed lid is the fur around the eye carried across it, with a soft curved lash line; no ring of the eye's outline or a patch of iris colour is left, and a panda hamster keeps its dark eye patches. |
| Grown-ups → Helpers with the helper set (`?ent=helper.set`), then a pet's room | The room stays clear. When the auto feeder fills the bowl it rolls in from the right, wobbles, and is gone again after about four seconds. Nothing asks you to fill it. In the Big House the feeder, the yellow ball launcher and the blue tidy robot stand along the wall; switching a helper off takes its machine away. |
| A fish with helpers | No machine comes into the tank. |
| First visit of the day, with a pet | The drawn red present with a mint paw badge on its corner waits in the room before the everyday present. Tapping it pops "+4" (5, 6… up to 9), the pet perks up, and a white card of seven paws shows the new paw turning gold, then fades after about 3 seconds. It does not come back until tomorrow; the seventh paw is a gold star worth 25 and starts a fresh card. Skipping days costs nothing: the next visit stamps the next paw. |
| Open a present, stay in the room | Under the stars a small present with **2h 40m** counts down; the present itself comes when it is time. |
| Care until today's care stars are full (Goals shows "Care stars today: 120 of 120") | The next care says "Today's care stars are full! More in 6h 05m. Goals and presents still pay." once that day. |
| A pet's room | Its meal verbs (Bowl, Hay, Sprinkle…) and **Photo** carry the same badges. |
| Home → the star chip | **Today's goals**, as above; Home itself has no list of them. |

## Something to grind: the Arcade and tap hearts

| Step | Expected |
| --- | --- |
| A room → **Play** → **Arcade** | "Bubble pop": blue bubbles float up a painted sky for 30 seconds; each pops as you touch it (+1), a golden one is +5. The score and the seconds stand in the picture's corners. |
| Let the round end | A card with the score and the stars it earned, and **Play again**; the line reads "Play stars left today: 138". The star chip and goals show the stars. |
| Play rounds until the bonus stars are used up (150 a day) | Later rounds still pay: a quarter of what they earn, at least one star. Nothing is ever taken away; there is no timer to wait out. |
| The cross | Back to the room the Arcade was opened from. |
| Tap the baby or pet in its room again and again | Hearts and a giggle each time, and a white pill on the right counts "3 / 10"; the tenth tap reads "+1 star!" and pays a play star. |

## Upgrades

| Step | Expected |
| --- | --- |
| A room → **Grow** → **Upgrades** (or Shop → **Home upgrades**) | "Upgrades", the stars to spend, and four rows: **Present basket**, **Toy box**, **Star jar**, **Cuddle cushion**, each with its picture, what the next level brings, five pips and its price in stars (green when you can afford it, white when not). |
| Buy a level 1 | "Toy box is now level 1!", a star burst, the first pip turns yellow, the price reads 90, and the stars drop by 40. |
| Buy level 3 of anything | The button reads **Building** with "ready in 10m" counting down under it; the next pip is pale yellow while it builds; every other button says one builds at a time. After 10 minutes the level is there (also after closing the sheet or the game). |
| Toy box level 2, then the Arcade | Rounds last 36 seconds and golden bubbles come more often. |
| Cuddle cushion level 3 | The tap-heart meter reads "x / 7". |
| Star jar level 1 | "Play stars left today" starts at 170. |
| Present basket | The present's countdown is 10 minutes shorter per level; at level 5 each everyday present holds 2 more stars. |

## Journey: badges, album, life paths, dream home and rescue

| Step | Expected |
| --- | --- |
| **Journey** on the main menu | A page with five doors and nothing else: **Badges**, **Sticker album**, **Life paths**, **Dream home**, **Little Paws**, each with a picture, a count once it has begun ("12/148") and a pink dot while something waits. Each opens a page of its own; the cross goes back to the doors. Badges has the days in a row (seven discs, the seventh a present) and, three across, a medal for each badge (**Little chef, Present finder, Perfect player, Bubble popper, Home builder, Always there, Goal getter**), faded until it is won. A tap on one says "3 of 10 meals". |
| Give 10 meals in all | **Little chef** moves to the front on yellow with a star and "+10"; the menu's **Journey** and the **Badges** door get a pink dot. Tap it: "+10 stars!", a bronze medal, the next tap says "10 of 100 meals", and the dot goes. |
| Care on seven days in a row (playtest: **Next day** with care each day) | Each day fills a disc with a tick; on day 7 the toast reads "7 days in a row! +30 bonus stars". Missing a day starts the run at 1 again; the best run and every badge stay. |
| Play Bubble pop rounds, open presents, buy upgrade levels | **Bubble popper**, **Present finder** and **Home builder** count up. |
| Journey → **Sticker album** | Nine pages, three across: **Pets met** (breeds you have adopted or helped at the rescue), **Medals**, **Home rooms**, **Rescued** (of 10), **Looks**, **Palettes**, **Pet gifts**, **Upgrades** and **Cat friends**. An empty page is a dotted outline, a started one a card with its count, a full one green with a tick. A tap says how to fill it. The door shows all of them together. |
| Journey → **Life paths** | A winding trail of stops joined by little dots: done stops wear a tick, the one ahead is yellow with "Up next", later ones are faded; each has its name beside it, and a tap says how to get there. A pet walks Arrival, First trick, Grown, Adventure, Pet show, Best friend and Golden years. With more than one companion, a row of faces on top switches trails. |
| Journey → **Dream home** (before 3 goals) | A pink roof and chimney over six rooms, each a faded picture with a lock; under it one line, "Next: Garden", "0/3" and a bar. A tap on the line shows every area on one winding road; a tap on a room says what it needs. |
| Meet 3 daily goals | A yellow **Build it!** stands beside the words in a room, the menu's **Journey** and the **Dream home** door get a pink dot, and the Garden's card reads **Build it!**. Tap the chip or that card: a full-screen card celebrates the new area and its gift for the pets, the room gets its colours, and the page moves on to "Next: Playroom". **See it** opens a pet's room, where the gift stands; with no pet, or only a fish, the button reads **Great!** and closes the card. Built from the road over the **House** tab, the house behind it shows the new room, and the line under it says what to do for the next. |
| A pet's room after building | A flower pot stands where the wall meets the floor, on the left, and the newest room's gift on the right: toy chest, treat jar, night lamp, paddling pool or climbing tree. Never more than those two; Home shows none. A pen keeps them behind it; a fish tank has none. All of them stand in the Big House. Web preview: `?home=1` to `?home=6` without saving anything. |
| Journey → **Rescue** ("Little Paws") | The pet staying at the rescue in its room, with its name, "Street cat · 3 to go", three hearts and a green **Visit today**; a yellow card ("Help your first pet", "1 more to be a Kind helper"); and a dotted card where the photos of the pets you help will hang. |
| **Visit today** | The rescue sheet opens on the guest: "Say hello to Pip!" (later "Pip remembers you! Visit 2 of 3"). The usual meet-and-greet; once Pip trusts you: "Pip is so happy you came!" and **Say goodbye for today**. Tap it: back on the Rescue page, one heart filled, "Pip loved your visit. See you tomorrow!", and the button reads **Back tomorrow**. Leaving a visit with the cross counts nothing. |
| Between two visits, open a new breed (or Developer mode) or name one of your pets like the guest | The same guest still waits, with the same name, breed and coat. |
| Visit on two more days (playtest: **Next day**) | The third visit: hearts, "Pip found a family! You're a Kind helper: +15 stars.", "1 pet helped", "2 more to be a Foster friend", Pip's photo on the wall, and a dog arrives. Titles: Kind helper (1), Foster friend (3), Rescue hero (6), Shelter of the year (10). Missing days takes nothing away. |

## Hand-drawn pets

| Step | Expected |
| --- | --- |
| Adopt any pet, in any coat | The room shows the hand-drawn pet (soft fur, glossy eyes, cocoa outline), standing on the floor line. |
| **Nap** (or wait for night) | It lies down to sleep in its own drawn rest pose, crossfading from awake. |
| Raise it to grown (playtest **Next day**) | The grown drawings: bigger and longer, the same face and markings. |
| Room → **Style** → **Clothes** | **Dress up** with three tabs. **Hats**: sixteen hats in two rows that slide, each on this pet; a tap puts it on, and **No hat** takes it off. One with a small crown is from a pack that isn't owned: it is tried on, **Get the pack** leads to the shop, and closing takes it off again. **Neck**: a collar, a small bow or a bandana (a hamster a bow, a fish a tank castle) in the chosen colour, awake and asleep. **Coat**: its breed's coats. |
| The same with a street cat (Oyen, Susu ...) | **Hats** work as for everyone. Nothing is drawn for its neck yet: a line says that trip presents fit, and a tap on that opens **Presents**. |
| **A pet** → a species → **Choose a breed myself** | Picture cards in a row that slides sideways: each breed is its portrait (the chosen one in the chosen coat), with its name small underneath and its status (Free, Earned, Locked, Owned, Premium, Soon) as a chip over the picture; locked breeds are faded. The coats under them are small portraits of that breed in each coat. On the name page and in **Decor**, the wear button shows the pet wearing it, the colour button a colour swatch and the coat button the pet in that coat, each with a one-word caption. |
| Adopt any cat or dog (try a few breeds and fur lengths) and watch it walk, play and nap | The browser console says "HD motion art in use for" that breed. The moving pet's outline is as sharp as its sitting portrait's, with no seams in the body, and the belly under a walking cat keeps its shape from step to step. A visiting neighbourhood cat is sharp too. |
| Breed picker | **Sphynx** and **Dachshund** are adoptable (premium). |
| Breed picker (cats, with Developer mode) | **Persian** and **Norwegian forest cat** are listed, each with its drawn coats (Persian: White, Cream, Blue, Black). In the room each walks, sits and naps with its own side-view drawings. |
| Breed picker (dogs, with Developer mode) | **French bulldog**, **Shih tzu** and **Pekingese**; the Shih Tzu's coats read **Gold and white**, **Black and white** and **Liver and white**. |
| Grown-ups' shop → **Pets** | A bag of **Royal pellets** and the **Showtime tricks** pack, $1.99 each: no cat or dog breeds and no pack for them, since those come from Pet Wish. Rabbits, hamsters and fish open their pack and breeds. **Home** doesn't list Every breed. |

## Reminders

| Step | Expected |
| --- | --- |
| Home → the lock → the check → **Reminders** | "Reminders" with Breakfast, After school, Dinner and Bedtime, all Off. |
| Turn on **Breakfast** and **Dinner**, then try **Bedtime** | Their switches read **On**; Bedtime says "Two reminders a day at most. Turn one off first." |
| Leave BAIby open past 07:30 with breakfast not given, in a room or on a page such as Home or the Star shop | A small hint at the top, under the room's name or the page's title: "Breakfast time for Mia" (with every companion that has breakfast). It comes along when you open another page or a room. Tap it to hide it; it shows once. One that is due while you adopt, wish or say goodbye waits until you are done. |
| **Android APK:** turn on the first reminder | Android 13 and later ask "Allow BAIby to send you notifications?". Saying no shows "Phone notifications are off for BAIby. The reminder still shows while BAIby is open." |
| **Android APK:** with a reminder on, close BAIby before its time (for example Dinner before 17:30) | At the reminder time a "BAIby" notification reads "Dinner time for Mia". Feeding dinner first, then closing BAIby, drops it. Opening BAIby clears shown reminders. Turning all reminders off cancels them. |

## Stars, goals and levels

| Step | Expected |
| --- | --- |
| Care for anyone (feed, play, wash, bed, a photo) | A small toast at the top: "+2 stars" (an on-time routine "+5 stars"). Care stars stop at 120 a day; nothing is ever taken away. |
| Home → the star chip | The carer level and the stars to the next one, and three goals with counts (for example "Give 3 meals · 1/3"). |
| Finish a goal, then all three | "Goal done: ...! +17 stars", then "All of today's goals done!" (15 a goal, 20 more for all three). A milestone adds 25. |
| Reach level 3, 5, 7, 10 | **Style → Outfit** shows Peach, Seafoam, Plum and Sunny with a "Level N" badge until earned; tapping a locked one says which level earns it. |

## Little Paws Rescue

| Step | Expected |
| --- | --- |
| **Adopt** → **A pet** → a species | "Little Paws Rescue": "Who would you like to meet?" and three pets, each with its picture, name and personality (Shy, Playful, Calm or Curious). **Choose a breed myself** opens the breed picker (every breed, earned and premium, as before). |
| Tap a pet | "Meet Pip": five ways to say hello. The one you pick turns yellow, and the line says how to do it. The right one for the moment fills a heart (three to win its trust) with floating hearts; a miss keeps it awake but unsure (a worried face) with a few words ("No treat yet!"). Every line is a few words; the moving hint on the pet shows how to do each gesture. |
| Three steps | "Pip chooses you!" (a perfect meeting adds 25 stars), then **Take Pip home** opens the name page with its rescue name, which can be changed. |

## Grown-ups' shop

| Step | Expected |
| --- | --- |
| Home → the lock → the check → **Shop**; or **Shop** on the main menu → its last row, **Grown-ups' shop** → the check | A page with four tabs: **Pets, Wear, Helpers, Home**. Wear has the four hat packs and the cats' bandanas & bows. The first card is as wide as the page (the Royal pellets on Pets, in purple and gold); the others are two across, each a picture, its name and its price ("$2.99 a month"), or a tick and **Yours**, **Active** or **Included**. Rabbits, hamsters and fish have one card each, which opens a shelf of their breeds. The babies' outfits show only in a home that has a baby. At the end, "Prices in US dollars. The app store shows yours." **Restore purchases** is in the grown-ups' settings. |
| Tap a card | Its own sheet: a big picture, what is inside, and **Get it · $1.99** or **Start plan · $2.99 a month**. A test build adds it for free, then offers **Remove (test)**; other builds say checkout opens when BAIby is in the app stores and charge nothing. The cross goes back to the same shelf. |
| The cross of the check, or of the shop | Back to where it was opened: the Star shop, a pet's **Tricks**, or the grown-ups' settings. A little moment that is waiting doesn't come in between; it opens with the room the next time. |
| Grown-ups → **Helpers** | Four rows with a switch: Feeding, Play, Tidy and Rest. |

## Adoption story

| Step | Expected |
| --- | --- |
| Name a pet and tap **Welcome home** | "Get the home ready": three things in the species' words (a cat: a cosy bed, the food bowl, a feather toy; a fish: fresh water, plants, a few flakes; a rabbit: the hutch, the hay rack, the litter tray). Each tap ticks one off; **Bring Pip home** wakes up when all three are done. |
| Tap **Bring Pip home** | The adoption certificate to sign: the official name (change it here if you like) and "Sign here with your finger". **Sign & welcome home** asks for a name and a signature first; then Pip is adopted with that name, an OFFICIAL stamp lands with a burst of stars, and the certificate shows the name, the gotcha day and the signature. **Done** opens the room. |
| Open the pet's room on days 2 to 7 (Next day) | The first visit each day opens with a first-week line ("Day 3: Pip is learning your voice..."), ending "Day 7: Settled in!". |
| Open the room on the pet's gotcha day a year later | "Happy gotcha day, Pip!" with the certificate and the days together. |


## Fur and trims

| Step | Expected |
| --- | --- |
| Adopt a long-haired dog or cat (Golden, Poodle, Samoyed, Pomeranian, Border collie, Ragdoll, Maine Coon) and tap Next day 9 times | The coat is getting fluffy: the pet switches to its hand-drawn Fluffy coat (fuller cheeks, chest and tail), and a **Trim** tile appears in the care tray. Left longer it turns Overgrown: stray tufts at the cheeks, chest and ears. Medium coats (Corgi, Shiba, Husky, Tabby, Calico, mixed breed) take about 13 days, short coats about 18; a Sphynx, rabbits, hamsters and fish never need a trim. |
| Keep going to day 14 | Grown out: longer tufts, the tile reads **Trim!**, and once a day the room opens with "Pip's fur has grown into their eyes. Time for a trim!". |
| Tap **Trim** | "Snip, snip!", a brush wiggle and stars; the tufts are gone and the tile hides until the coat grows back. The trim day is saved with the household. |

## Baby hair and haircuts

| Step | Expected |
| --- | --- |
| Adopt a baby | Its hair is growing out: Coils, Smooth and Tuft look as they always have; Curls are a little shorter than the full curls. No Haircut tile yet. |
| Tap Next day 6 times (about ten days after the starting point) | The hair is long and a little wild (for Curls, the full curls), and a **Haircut** tile joins the care tiles. |
| Tap **Haircut** | A snip, a happy bounce and stars, no words: the hair is short and neat, and the tile hides. Three days later it is growing out again; about ten days after the cut the tile comes back. The haircut is saved with the household. |
| Change the hairstyle in Style while the hair is short or long | The new style shows at the same length. Journal photos keep each style's everyday hair. |

## Wants and gifts

| Step | Expected |
| --- | --- |
| Open a pet's room between 07:00 and 21:00 | In most four-hour stretches the care sheet says "· Wants a walk" (or a game with the wand, a cuddle, floor time...), that tile turns yellow, and the room opens with "Toffee would love a walk!" once a stretch. None at night. |
| Do the wanted care | "That's just what Toffee wanted!" with a shower of hearts; about half the time "Toffee brought you a present: the perfect stick. It's on the gift shelf." The glow goes until the next stretch. |
| Open **Growth** | A present chip reads "3 gifts". The shelf is saved with the household. |

## Presents

| Step | Expected |
| --- | --- |
| Open the nursery or a pet's room two to four hours after adopting (or after the last present) | A drawn red present with a mint bow bobs on the floor, at the left of a baby's room or beside the pet. Tap it: "Toffee left you a present: 3 stars!" (1 to 5) with floating stars; the star count goes up (outside the daily care cap). The next one comes two to four hours later. |
| Keep every bar at 75% or more on seven days in a row (any visit that day counts) | About half the time the present is the drawn golden one with a plum bow and a star: "A rare golden present from Toffee: 30 stars!". For a pet, about 1 in 20 rare presents is a colour palette instead (Bubblegum pink, Mint, Lavender, Sky blue or Sunset), never one you already have. |
| Pet's room → **Style → Room** → **Coat** | Steps through the coats the household has for the breed and then any palette coats won; the pet changes at once and keeps it after a restart. A palette is dyed over the breed's own drawing, so the pet keeps its shading, markings, eyes, nose and blush in the new colour, awake, asleep, with fur grown out and with every feeling. A cat or dog walks, plays and does its tricks side-on in that colour too, also in the Big House and on its trips' postcards. |
| The same on a pet from **Pet Wish** | Only its unlocked skins are in the round. With just the basic one: "Find this pet 3 more times in Pet Wish for its Sable coat.", on two lines where the screen is narrow, and nothing changes. |
| The same on a pet with a single coat, or a street cat | The line says that rare golden presents can hold a colour palette; for a street cat, "Oyen is one of a kind: a street cat keeps the coat it came with." |

## Moods and dreams

| Step | Expected |
| --- | --- |
| Get a gift from a met want | The care line reads "· Delighted" for two hours (unless a bar mood such as Restless or Grumpy comes first). |
| A new milestone (first fetch, first pounce...) | "· Proud" for a day. |
| Meet a want | "· Playful" for the rest of that stretch. |
| Open the room while the pet naps or rests | "Shh, Toffee is dreaming of the perfect stick and your big game together. Little paws twitch." Made from the newest gift, a recent playing, cuddle or story photo, or the latest milestone; nothing is said before there is anything to dream of. |

## Rituals

| Step | Expected |
| --- | --- |
| Open a pet's room between 06:00 and 11:00 (its own time) | Once a day the room opens with its morning hello, in the species' way ("Good morning! Toffee does the morning wiggle..."; a hamster is curling up after its night). |
| Open it between 19:00 and 23:00 | Once a day, the goodnight ritual ("Evening! Toffee brings you a toy, then circles three times on the bed."). A memory, the first-week story or a celebration comes first when there is one. |

## Personality

| Step | Expected |
| --- | --- |
| Adopt from Little Paws Rescue, then open **Growth** | The age line ends with the personality met at the rescue ("Day 3 · Puppy · Playful"). A pet chosen from the breed list takes its breed's leaning. |
| Watch its wants over a few days | A playful pet wants games more often (a dog fetch, a cat the wand), a calm or shy one cuddles and grooming, a curious one walks or the wand. |

## Life events

| Step | Expected |
| --- | --- |
| Open a pet's room from its second day on | About two days in three, "A little moment" opens once a day when the room has nothing more pressing to say: e.g. "A rumble of thunder! Toffee dives under the sofa, eyes wide." with two or three choices. **Later** closes it for this visit. |
| Pick a choice | The outcome ("You sit close and talk softly. Toffee creeps out and leans on you.") ends "Toffee is growing up gentle." with hearts. No choice is wrong. |
| Open **Growth** after a few moments | The line under the cards starts with the leading traits ("Gentle and playful so far.") before the gift shelf. |
| Open the nursery from the baby's second day on | Babies have their own moments about two days in three (a dropped spoon, a barking dog outside, a visiting baby, the same book again, bath bubbles, the mirror, a wobbly sit-down) with the same choices and traits. The outcome shows in the nursery's status line, and the baby's Growth line shows the leading traits. |

## Toddler chapter

| Step | Expected |
| --- | --- |
| Raise a baby to walking and first words, then to day 21 (or Bond 60) | The age line and Home card say "Toddler", and the room opens with "Pip is a toddler now! First little sentence: \"More banana, please!\" A new chapter begins." with stars (+25). The walker art stands in until the toddler illustrations arrive. |
| Feed milk, banana and oats | Each food counts once; with all three: "Pip has tried every food!" (+25 stars). |
| Change the nappy (Wash → nappy) five times | "Potty time! Pip is learning: 3 of 5.", then "Potty trained!" (+25 stars). |
| Answer the neighbour's baby or the park playdate moment | "Pip made a first friend!" (+25 stars). |
| Open **Growth** | A chip reads "Toddler 2/4", and the line under the path says what is left ("Next: foods 2/3 · potty 3/5"). |

## Friends

| Step | Expected |
| --- | --- |
| A playdate moment (a pet: "Biscuit, the beagle next door, comes over to play with Toffee!"; a baby: "Sam, the neighbour's little one, comes over.") | Any choice brings that friend closer. Growth shows a "1 friend" chip (later "2 friends"); Journey > Album reads "Closest friend: Biscuit (new friend)" and later friend, good friend, best friend. Each companion has two possible friends with fixed names. A friend never shares the companion's name (a dog named Biscuit gets Pepper or Rocky instead), and the two friends never share one. |
| Play often | At 80: "Toffee and Biscuit are best friends now!" with +25 stars, once. |
| Once a friendship reaches 30 | Little fall-outs can happen ("Toffee and Biscuit both want the same toy. A grumble!"; a toddler: "Sam took Pip's favourite toy..."). Every choice ends in making up, which brings them a little closer. |
| A week without a playdate | The friendship fades by 2 a day, never below a new friend. |

## Little kid chapter

| Step | Expected |
| --- | --- |
| Raise a toddler to day 35 | The age line and Home card say "Little kid". The next nursery visit opens the first school day moment ("It's Pip's first day of school!"); any choice: "First school day done!" (+25 stars). |
| The next day | "Pip wants to try something new after school": Music lessons, A drawing class or Swimming lessons; the choice is the hobby (+25 stars). |
| Play with the rattle or plush | Playtime is practice: "Pip practises drawing: 3 of 5."; the fifth brings a recital, a drawing on the fridge or a swimming badge (+25 stars). |
| Become best friends with a playmate | "Pip has a best friend!" (+25 stars). Growth has a "Little kid 2/4" chip |

## School kid chapter

| Step | Expected |
| --- | --- |
| Raise a little kid to day 60 | The age line and Home card say "School kid". The next visit opens "Today Pip learns to ride a bike!"; any choice: "Pip can ride a bike!" (+25 stars). |
| Read a story | Story time is homework: "Homework time! Pip works on spelling and sums: 2 of 5."; the fifth: "Report card day! \"Pip tries so hard and is kind to everyone.\"" (+25 stars). The report card praises effort, never cleverness. |
| After two homework sessions, the next visit | The talent show moment; any choice: "Pip was a star at the talent show!" (+25 stars). |
| Make up after a fall-out with a friend | "Pip made up after a fall-out, kindly and bravely." (+25 stars). Growth has a "School 1/4" chip |

## Teen chapter

| Step | Expected |
| --- | --- |
| Raise a school kid to day 90 | "Teen" on the age line and Home card. The next visits open the chapter's moments, one a day: finding a passion (the sports team, the art club or the drama club), a first job walking the neighbour's dog, a disagreement about staying out later talked through, and the school dance. Each: +25 stars. |
| Grown-ups (behind the check) | Two rows with a switch, **Talk time typing** and **Teen first crush**, both off by default. |
| With **Teen first crush** off | The dance moment: "It's the school dance! Pip is going with a group of friends." |
| With it on | Instead: "Pip keeps mentioning someone from art class, and goes a bit pink." Choices to listen kindly, say the feelings are normal, or go with the whole group; at most one shared dance. Nothing beyond that. |
| Open **Growth** | A chip reads "Teen 2/4". |

## Moving on and the life album

| Step | Expected |
| --- | --- |
| From the toddler years, Growth → **Baby report** | It is a "Life report": Interests becomes "Life album" with three lines, e.g. "Chapters: toddler, little kid · 6 of 8 goals", "Hobby: drawing · Passion: art · Brave and gentle", "Closest friend: Sam (good friend) · Path: university". |
| Answer all four teen moments, then reach day 120 | "Pip is 18 and finishing school! Caps in the air. What comes next?": Study at university, Art or drama school, or Learn a trade. Any choice: "Congratulations, Pip! Off to university..." with a shower of stars (+50). |
| After graduating | The age line and Home card say "Grown up". Pip stays in the home; nobody has to leave. |

## The pet's journey

| Step | Expected |
| --- | --- |
| Once a pet is grown, open its room | An adventure in its own way: a dog's day at the beach, a cat's garden expedition, a rabbit's meadow, a hamster's cardboard castle, a fish's tank makeover. Any choice: "Toffee's first big adventure!" (+25 stars). |
| The next visit | The local pet show: a blue ribbon, Friendliest Pet or Best Behaved (+25 stars). |
| Best friends with a neighbourhood pet | "Toffee has a best friend in the neighbourhood!" (+25 stars). |
| Day 150 | "Senior dog", "Wise old cat", "Senior bunny", "Old timer" (hamster) or "Wise old fish" on the age line and Home card, and "Toffee is in their golden years: a little slower, a lot cosier, and loved just the same." (+25 stars). Pets never die. |
| Growth | A chip reads "Journey 2/4" (then "Journey done"). |

## Cats on the move

| Step | Expected |
| --- | --- |
| Open a cat's room and leave it alone for a minute | The cat turns side-on and walks about (its legs step with the distance), then stops to do something: a wash, an ear scratch, a stretch, a yawn, a loaf, a belly roll, chasing its tail, zoomies, pouncing on a toy mouse or watching a butterfly. Sleepy, it kneads a quilt and naps on it. Now and then it turns round to you and sits. It never tilts, hops or slides along while it sits facing you, not even while its drawings are still loading (a slow connection): then it waits where it is. The walking cat is drawn in the same cartoon style as its front portrait and at the same size as it sits, so turning to face you doesn't jump; the walk is smooth (64 steps a stride, not 32). |
| Tap or stroke it, or give care | It turns to face you straight away, with its face and feelings as before. |
| Play with the wand | It sits side-on and bats at a yarn ball swinging on a cord. |
| Adopt a cat and pick **Street cat** | Five cats, each with its own name: Oyen, Oyen Lean, Biskut, Susu and Bara. The Style tab keeps its coat ("one of a kind") and has nothing to wear yet. |
| Open a dog's room and leave it alone a little | The dog walks about side-on in the same cartoon style as its portrait, then does something: sniffs along the floor, scratches an ear, chews a bone, says hello with head tilts, shakes off, gives a paw, sits pretty, howls, licks a paw, rolls over, play-bows, does zoomies or chases a butterfly. Stopped, it sits facing you at its portrait's size. **Fetch** sends it running after a ball and bringing it back when there is room. |
| Stay in an awake cat's room about a minute (or add `?visit=1` to the Web preview URL for a visit after a few seconds, then every half minute) | A neighbourhood cat walks in from the side, and the line under the pet says "A neighbourhood cat has come to see Toffee! Tap the visitor to say hi." It settles on its own side of the room (the pet walks off if it stood there, and keeps to the other side), does something and walks back out. |
| Tap the visitor | Hearts and "You met Bean! ... Cat friends: 1 of 8 neighbours." It rolls over or stays a little longer. Journey > Album shows a **Cat friends** page (street cats you have and neighbours met, out of 13). |

## Tricks and profiles (Rescue & Raise, part 1)

| Step | Expected |
| --- | --- |
| Open a dog's or cat's room, **Grow → Tricks** | "{Name}'s tricks": Girl or Boy, its trait and "2 of 12 tricks"; four tabs, **Smarts**, **Energy** and **Charm** with one to five stars (a new pet has one or two, and its trait's stat starts at two) and **Showtime** with a crown; then the tab's tricks as cards. A trick it has the stars for shows its practice as five pips, one it hasn't reads "Needs 2 stars" with a lock. |
| Pick a trick and **Train · 3 left** | The command shows big ("Paw!") over a bar. Tap **Treat!** in the green: "Good girl!" (or boy) and the pet does the move side-on. Three tries, then "+N Smarts" or the trick's practice. |
| Train the same trick until 5/5 | "{Name} learned Paw! +10 stars", stars float and the star toast shows. The card gets a tick and **Learned**; **Show me** makes the pet do it any time. |
| Play with the wand until the pet curls up asleep (energy under 30), then **Train** or **Show me** | It wakes and stays up for the whole game, does the move on every good try, and lies down again a few seconds after. A sick pet stays in bed: **Show me** and **Train** are greyed ("When well") and the line says it feels too poorly for tricks. |
| **Show me** on the same trick again and again; a grown cat's **Zoomies** on a phone | It does the move each time. The cat dashes left and right across the room rather than chasing its tail. |
| Train three times in a day | The button says **Tomorrow**. **Next day** (playtests) brings three more. Show me still works. |
| Leave a dog alone after it learns Paw, Beg, Roll over or Sing | It does that move now and then on its own; before learning, it never does. Cats keep all their own moves. |
| Hamster, rabbit or fish | No Tricks tile. |
| Reload | The profile, stars, practice and today's sessions come back. A pet never trained keeps the same profile every time. |
| Tricks → **Showtime** tab, without the pack (`?dev=1` off) | Six tricks marked "In the shop"; the line says "Showtime: 6 tricks for every cat, $1.99 in the shop." The button says **See in shop**: after the grown-up's sum, the shop opens on Pets with the pet's species picked, the **Showtime tricks** card second. |
| Get the pack (test build: "Get it", or `?ent=tricks.cat.showtime` / `tricks.dog.showtime`), back to Tricks → Showtime | The tricks are ready to learn (0/5) and train like the others; learned ones show with **Show me**. Until their own art arrives each uses the nearest drawn move (Play dead rolls over, Spin chases its tail or plays, High five and Wave paw or bat, Dance begs, Sit pretty and Peekaboo groom). The pack is per species: the cat pack does nothing for a dog. |
| Remove the test pack | Showtime goes back to "In the shop"; what the pet learned comes back if the pack does. |

## Paw Power and the heart jar

The rules are in [paw-power.md](paw-power.md).

| Step | Expected |
| --- | --- |
| Open a saved home with pets, from before this feature or after four hours away | A full screen: "Good morning!" (04:00 to noon) or "Welcome back!", the hearts counting up, and each pet with its share. |
| **Collect** | Hearts fly out, "Collected!", and the hearts there are to spend. **Level up {Name}** opens that pet's sheet; **Later** closes. With too few hearts for any level it closes by itself. |
| A pet's room | Its number on the right of the name plate; a berry dot while a level can be paid for. |
| Tap the number | "Paw Power": the number, the level, **Level up** with "+N" and its price, and two quiet lines: **Gifts 7/30** and how far its crown is ("Crown in 47 fed days"). A tap on **Gifts** unfolds Smarts, Energy and Charm filling one after the other and the treats of its breed. |
| **Level up** | The number climbs by the "+N" the button showed, hearts float and the pet reacts. Every tenth level throws confetti. With too few hearts the button is grey and a tap says where hearts come from. |
| Home → **Hearts** | A jar at the side of Home; yellow with "Full" once it is full. A tap collects them; an empty jar says when it will be full. |
| **Next day** (playtests) | The jar is full. |
| Train a trick | The result adds "Paw Power +N!" when the number went up. |
| Reload | Hearts, levels and the gifts are the same. |

## Walks

The rules are in [walks.md](walks.md).

| Step | Expected |
| --- | --- |
| A dog's room → **Care** → **Walk**; a cat's room → **Play** → **Walk** | The path fills the screen, the pet runs in from the left on its leash, and "Slide to steer!" shows with a finger going up and down. |
| Slide up and down, and to the side | The pet goes where the finger is, never off the path. It is a little larger near you. |
| Run through treats, a star, a friend | A pop and the number goes up by one; a sparkle and five; hearts, a voice and three. |
| Run through a puddle, and into a stone | A splash, a slower moment and one more spot of mud on the pet; a little bump. |
| The end of the way | "What a walk!" with what was picked up, who was met, the splashes and the stars, then **Wash {Name}** and **Later**. |
| **Wash {Name}**, and rub over the mud | The spots get smaller and go, foam stays. "Now rinse the foam away.": the shower takes it. "Squeaky clean!", sparkles, and back in the room, whose words tell of both, and only then of what the helpers did. |
| **Skip**, or the phone's Back key on the way | Skip: the walk plays in the room as before. Back: nothing happened. |
| A pet with a hat or a crown | It stays on all the way, also while the pet turns; in the tub there is none. |
| A shiny pet | Its glitter goes along, on the path and in the tub. |
| Back while "Squeaky clean!" shows | The bath counts like any other. |
| Two fingers on the path or on the mud | The first one plays. When it lifts, the other goes on. |
| A second bath | Its bar starts empty. |
| A wide window, such as a tablet on its side | The tub stands in sight on its mat, and the path has everything on it to both edges. |
| A poorly pet, or an upset cat | No walk: the room says why. An upset dog goes, and is calmer for it. |
| Home from a whole walk and a wash | The bubble asks for neither again for ten minutes, also after a walk with another pet. |

## Better food, crowns and crown coins

The rules are in [crowns.md](crowns.md). `?dev=1&crown=1` brings every pet to its last meal before the crown, and gives crowned ones a coin.

| Step | Expected |
| --- | --- |
| A cat's or dog's room, for its very first meal | **Feed** feeds it at once. |
| Any time after that | **Feed** opens "Feed {Name}": Everyday, Special (blue) and Royal (purple and gold, with glitter), each with how long it lasts, its days to the crown and what is left in the bag. The tick is on the food the pet is switched to. A tap on another switches, also while the pet is full, and it is still so after a reload. |
| Grown-ups' shop → **Pets** → **Royal pellets** or **Special pellets** → the button, twice | "30 bowls added for testing" each time; the sheet and the card count what is left, and so does **Feed**. With `?store=pay` the pretend store does the same after two seconds; close the page while it says "Opening the app store…", open it again, and a bag that was paid for arrives once. |
| The big button | **Feed Royal** (or Special, or Everyday): the sheet closes, that bowl drops in front of the pet, and the bag has one less. With an empty bag it is **Feed Everyday**, with **Get a bag** beside it behind the grown-ups' check. |
| A full pet | While today doesn't count yet the button says **A little nibble**: it takes no bowl from a bag, and the day counts. After that, and for a crowned pet, it says **Full for now**. Switching still works. |
| The crown's line on the Paw Power sheet | "Crown in 47 fed days". Once crowned: "Crowned!", or the coins that wait; then a chip with "+N" stands under the house too. |
| Tap the line | "{Name}'s crown": the days to go, a bar and whether today counts. The cross goes back to the Paw Power. |
| Feed a pet on its last day | It eats, then a full screen: its picture, the crown coming down, confetti, "A crown coin every 3 days". **Hooray!** closes it and the crown lands on the pet. It never comes twice. |
| **Developer mode**: Grow → **Next day**, again and again without feeding | The days count down by one a day. When the name plate says "Day 60" the crown comes down; on Royal pellets with a full bag at "Day 30". A pet that was past day 60 without a crown gets it with the next tap. |
| Watch a crowned pet walk, sit, play and sleep | The crown stays on its head. On its back or shaking itself it shows none for a moment. |
| Home, once a pet has its crown | The pet wears it. While crown coins wait, **Family** at the side is yellow with "+N"; a tap collects those of every pet. |
| Leave a feeder on and never feed by hand | The days go down by one a day, by the food the pet is switched to; each serving of Special or Royal takes one from its bag. |
| Reload | Food, days, crowns and coins are the same. |

## The garden gate

The rules are in [garden-gate.md](garden-gate.md).

| Step | Expected |
| --- | --- |
| Home, in a home with pets from before this feature | The **Gate** corner is yellow and says "3 here". In a new home: the time to the first visitor, at most eight hours. |
| **Gate** with nobody there | The page: the garden with "Next visitor in …" over the friends book (0/29). |
| Tap a shadow | It shakes ("Who's that?"; a tap skips it), then its colours, name and tier, its gifts out of 30, "+1 {Breed} treat" and what it opened. |
| The green button | **Bring it home** for a kind the home couldn't adopt before, while there is room: the name page, in the coat it came in. **Give to {Name}** when a pet of its breed has treats enough: "Yum!", the gift and the Paw Power it gained. Else **Next visitor**, or **Done** after the last. |
| **Friends book** | 29 cats and dogs; the ones met in colour, with their treats. A tap says how often it came and its best gifts, or that it may come one day. |
| A pet's room → the Paw Power chip | Its treats, and "+1 {gift}" with the price in treats; grey with too few. |
| **Next day** (playtests) | The gate is full again. |
| After **Collect** in the morning, with somebody at the gate | **Who's at the gate?** opens Home and says hello to the first. |
| A shiny visitor | A twinkling shadow, "Shiny {Breed}!", 10 treats, and "Glitter for every {Breed}!". Style › Clothes then offers each of its coats once more with glitter ("Cream, shiny") to pets of that breed: the colour stays as it is, and little stars go round a pet that wears it. |
| Reload with somebody waiting | The same shadows. |

## Home Fame and the Ribbon Show

The rules are in [home-fame.md](home-fame.md) and [ribbon-show.md](ribbon-show.md).

| Step | Expected |
| --- | --- |
| Home, once a pet lives there | A line under the heading: the number, a bar and "Cozy Home at 300". Without pets there is none. |
| Level a pet up, then Home | The number climbs to its new value. |
| Reach 300 | In the room a note, "Home Fame 300! A present waits."; on Home the line is yellow, with a dot on the Home button. |
| The line → **Open** | "Cozy Home!" with its hearts and treats and "The Ribbon Show is open!", then **To the show**. Home's heading now reads "Cozy Home". |
| **Home Fame** | The number, the next title and what it brings, and the best of every breed with the strongest first. |
| A pet moves out | The number and its breed's card stay. |
| **Ribbon Show** with nobody entered | The week's theme and who scores +50%, the home's pets with +50% on the ones that fit, and **Send {Name}**. |
| **Send**, then three taps on **Now!** | Green is "Good!", its yellow middle "Perfect!", beside it "Oops!"; the pet jumps, spins and bows. The points count up, then the board of six with the pet's line moving to its place. |
| Close in the middle of the three | Back to the page; nothing counted, and it can start again. |
| Back on Home | The purple card is below the family, "again tomorrow", and the dot is gone. |
| **Next day** (playtests) | **Perform** again; the day before has a tick. |
| The week after | "The show is over!" with the last board, **Take the ribbon**: the ribbon, its hearts and its treats. The next week's theme follows. |
| The pet is on a trip, resting or sick | No button; the page says why. |
| Reload | The same rivals, points and ribbons. |

## Pet Wish

Start with an empty household (no `?dev=1`, or Developer mode off).

| Step | Expected |
| --- | --- |
| **Adopt** → **A pet** → **Cat** (or **Dog**), or **Make a wish** | The first cat or dog opens **Choose five** ("One wish brings one of them home with you."): five empty places on top (one Super premium, one Exotic, three Rare), then the 19 pets by tier, four across: Super premium, Exotic, Rare, each with "Pick 1" or "Pick 3". The Persian, Norwegian forest cat, French bulldog, Shih tzu and Pekingese are Super premium. **Or adopt a free pet for now** goes back to the rescue page. |
| Pick 1 Super premium, 1 Exotic and 3 Rare | Each pick fills a place and says its chance ("Russian blue: Rare, about 27% on this wish."). The button counts down ("2 more to choose"), then reads **Make my wish!**. |
| **Make my wish!** | A capsule shakes and opens on a full screen in the tier's colour, with the pet on a card: its tier, its name, "Comes home in its Seal coat" and **New!**. **Bring home** opens the adoption page in that coat only. Closing and reopening the app can't redraw it. |
| Close that card with its cross instead of **Bring home**, tap the star chip | **Today's goals**, with the cross back to choosing a pet. |
| **Wish** on the main menu (or the room of a pet that is no cat → **Play** → **Wish**) | The Pet Wish page: your wish list in a picture, one big yellow button, **Make a wish** ("Free today!" on it), a smaller **10 wishes** for 450 stars, one line, "A Super premium within 60 wishes", and **How wishes work**, which opens the chances. **Paw sparkles** has a row of its own only once there are some. |
| Tap **Paw sparkles** | Every Wish pet by tier with its price in Paw sparkles (600, 250 or 100), green when you have enough. A pet you have shows its next coat instead, for half; one with every coat says "Yours". Tap one and the button reads "Get the Corgi for 600" (or "480 more Paw sparkles to go"). Buying opens a capsule marked **Your choice**: a new pet can come home at once, a coat waits in the room's **Style**. The cross goes back to the sparkles, then to the wishes. |
| Tap **1 wish** while it is free | One pet revealed; no stars are spent. Back on the page the button shows 50 stars. A day later (device clock) it reads "Free today!" again; after missing two days, "3 free!" at most. |
| **1 wish** with too few stars | The button is white; a tap says how many stars it needs and where they come from. Nothing is drawn. |
| With enough stars, **10 wishes** | Ten pets one after the other, then all of them on one page, at least one Exotic or better; repeats count towards the next coat or give 10 Paw sparkles. |

## Pet trips

The rules are in [pet-trips.md](pet-trips.md). A trip takes 2, 4 or 8 real hours. To see a whole one in a minute, add
`?trips=fast` to the Web preview URL: an hour of a trip then takes half a minute, so the apple is 1 minute, the lunch box 2
and the picnic 4, at any time of day, every place is open from the start, and a best friend drops by every day at any hour.
Without it trips open with the garden (Journey → House, 3 daily goals), the lantern comes with the playroom and the picnic
with the kitchen.

| Step | Expected |
| --- | --- |
| Before the garden is built | No **Trip** tile. The garden on the road says what it brings: a flower pot for the pets, and pet trips. |
| Build the garden, open a pet's room → **Play** | A **Trip** tile with a backpack and a pink **New!**. |
| **Trip** | "Pack the bag": the pet (or a row of pets), a picture that says "Where to?", **How far?** (Apple 2 h, Lunch box 4 h, Picnic 8 h) and **Which road?** (Ball, Bucket, Lantern), then a little gift from the shelf if there is one. What isn't open yet is faded and says which room brings it. The green button says "Pack a snack and a toy" until both are in. |
| Pick a snack and a toy | They drop into the bag and the picture shows the place: "Somewhere new!" in the clouds, or its name once a pet has been there, with the time it is home. At a place you know, its friend's clue stands under "Little gift". |
| **Off you go!** | "On the way": the pet walks along its road with the bag on its back, says something now and then, and a line shows how far it is and when it is home. Late in the day the bag stands packed by the door instead: "Sets off tomorrow at 10:00", with **Unpack the bag**. |
| The pet's room meanwhile | An empty bed and a sign that says when it is back, two tiles (**Trip**, **Map**), no needs to look after. Home shows a wide card with a little road. |
| Halfway | A line at the top, "Mochi has a question for you!", and a pink dot on Home. The page asks one thing with two pictures, such as "Dig or splash?". "No hurry. If you’re busy, Mochi will pick one." |
| Home again | The bag stands beside the pet: "I’m home! Look what I found!". **Open the bag**: the postcard with the pet in it on the whole screen, what else was in the bag and the stars, then a friend, a present or a lucky postcard if there is one, and at the end the page of the place. |
| **Map** | Three tabs. **Map**: nine places on three roads, the ones not found yet in clouds. **Postcards**: "4 of 45 postcards", a row of five for each place; tap one to see it large with who went and the date. **Passport**: a page of nine stamps for each pet; all nine bring the golden backpack. |
| A place on the map | Its picture, what to pack for it, its friend with a clue ("One of my paws is cold"), the five postcards, what is found there, and **Go again**, which packs the same bag. |
| Bring the friend something it loves | "A new friend!" with a postcard of the two. The second time: a present to wear, **Wear it now** or **Keep it for later**. The third time: "Best friends!". |
| Style → **Presents** | The nine presents. Tap one to put it on, tap it again to go back to what the pet wore before. A dashed one says who has it, or that it waits at a place you haven’t found yet. The pet turns to you with it on. A cat or dog wears it while it faces you or rests, greets you face to face when its room opens, and faces you more often with one on. |
| A best friend, then open a pet's room between 8:00 and 20:00 | A few seconds later "Look who’s here!": the friend walks in and says something. **Say hello** brings a little gift, **Thank you!** lets it go home. One friend a day at most. Leave the room instead and it waits by the door. |
| Grown-ups → **Reminders** | A switch **Home from a trip**, off by default: "Mochi is home with a full bag". |
| Close the game while a pet is out, open it hours or days later | The trip went on. A bag nobody opened waits, nothing got hungrier or unhappier, and nothing was missed. |

## Sound

| Step | Expected |
| --- | --- |
| Tap any button | A soft tap. |
| Earn stars, finish all goals or level up | A sparkly star sound; a little fanfare for a level-up or all goals done. |
| Open a present, trim fur, take a photo, start a bath or brush game, pop a bubble | Present jingle, snip-snip, camera click, bubbles, a pop per bubble. |
| A little moment opens | A soft chime. |
| A pet enjoys care | Its little cartoon voice (a mew, a boof, or a chirp for rabbits, hamsters and fish). |
| Nursery, Home and adoption | A music-box lullaby, quietly looping. A pet's room has its own cosy loop. |
| Home → the lock → the check → **Sound** | "Sound off": everything goes quiet; switch it back for "Sound on" and a chime. Remembered on this device. |

## Hands-on

| Step | Expected |
| --- | --- |
| Tap the baby in the nursery, or the pet in its room (the open room above the care sheet) | A happy squash, bounce and wiggle (a hop and a tilt for a pet), three hearts and a giggle or the pet's voice. Cosmetic: care still comes from the tiles. Buttons and sheets keep their taps. |
| Watch a cat, dog, hamster or rabbit for half a minute while it is awake | It blinks every few seconds, now and then twice in a row; fish don't blink, and neither does the Domestic Shorthair yet. Stroke a cat a few times: it answers with a slow blink. |
| Rescue → meet a pet → choose an approach | The tile turns yellow and the line explains the gesture: **Sit quietly**, don't touch for 3 seconds (a countdown; a touch starts it again). **Offer a hand**, hold a finger on the room for a moment. **Give a treat**, drag the treat icon up to the pet. **Gentle stroke**, swipe back and forth 3 times. **Toy**, tap 4 times to wiggle it. An icon follows the finger and the pet reacts to each step. Tapping the yellow tile again does it at once. |
| Adoption certificate | The signing area is two and a half times taller. |
| Android test APK → Grown-ups | The Developer mode switch is there and works (test APKs build with BAIBY_PLAYTEST). |

## Kittens and puppies

The rules are in [families.md](families.md). `?dev=1&family=1` gives every pet its crown, makes the kittens and puppies grown, ends every break and fills the purse to 20 crown coins. **Grow → Next day** in a pet's room brings the baby.

| Do | See |
| --- | --- |
| Home, the row with the crown coins | **Family** at its right while no coin waits. It opens the page with the two that suit best. |
| The crown sheet of a crowned cat or dog | **Start a family** opens the page with that pet as one of the two. |
| The Family page | Both parents looking at each other with their crowns, a basket and a heart; every cat and dog as a card with Girl or Boy and, unless it is ready, what it waits for: the days to its crown, a moon with the days of its break, "Too young", "Out" or "Poorly". |
| Tap another pet | It takes its place, and the other one changes when the two don't suit (the same kind, a girl and a boy, not family). |
| "Their kitten could be" | A picture of each breed it can be, and a bar with the least and the most of each gift. |
| Something is missing | **Make a nest** is pale and the line under it says what: a crown, a break, a room, coins. A tap makes the line hop. |
| **Make a nest** | 10 coins less, somebody under the blanket, and the time to go. Home shows the nest's card; both parents show a break of 14 days. |
| The nest of two dogs | The ears under the blanket hang down; a kitten's stand up. |
| Fill the home while there is a nest | The last room stays free: "The last room is kept for the baby." |
| Come back when the time is up | "Your kitten is here!" in the rooms, on Home (**Meet**) and on the page. **Meet your kitten**: a shadow that shakes, then "It's a girl!" with its breed, gifts and character. **Later** leaves it in the nest. |
| **Choose a name** | The baby large, a field, **Welcome home!** It moves in and its room opens. An empty name says so. |
| The baby's **Paw Power** | Its gifts as on the birth screen, under "From {mother} and {father}". |
| The Family page with the grown, crowned child | It never suits its mother or father, a grandparent, a brother or a sister. |
| Reload at any point | The same baby, time, coins and breaks. |
| Grown-ups → **Reminders** | A switch **A new kitten or puppy**, off by default. |
| **Android APK:** with that switch on and a nest under way, close BAIby | When the baby is here a "BAIby" notification reads "Your kitten is here! Who is under the blanket?"; at 08:00 when it comes in the evening or at night. |
