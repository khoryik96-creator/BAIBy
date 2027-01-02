# Store release: listing, privacy and the kids-category checklist

**Status: preparation.**

This page holds:

- what to paste into App Store Connect and the Google Play Console;
- the privacy answers, based on what the code does today;
- what still has to be built before the first submission.

The audience is **kids and families**, so the app goes into Apple's **Kids Category (ages 6–8, or 9–11)** and Google Play's **Designed for Families** programme (ages 5 and up).

## Store listing (draft copy)

**Name:** BAIby: Baby & Pet Care

**Subtitle (Apple, 30 characters):** Raise a baby, adopt a pet

**Short description (Google, 80 characters):** Care for a baby or a rescue pet, watch them grow, and make memories together.

**Description:**

> Welcome a baby or adopt a rescue pet: a cat, dog, rabbit, hamster or fish. Feed, cuddle, play, bathe and
> tuck them in, and watch them grow from first steps to first words, and from puppy to wise old dog.
>
> - **They remember you.** Your little one remembers the days you shared, wants things of their own and brings
>   you little gifts.
> - **A whole life story.** Toddler, first day of school, hobbies, friends and the school dance. Every choice
>   shapes who they become.
> - **Real care, gently.** A daily routine, mini-games for playtime and bath time, the vet when someone is
>   poorly. Nobody is ever lost because you were away.
> - **Make it yours.** Name and sign the adoption certificate, choose outfits, coats and room colours, and fill
>   your home with up to four little ones.
> - **Made for families.** No ads. No data collected. Purchases sit behind a grown-ups check, and nothing is
>   random.

**Keywords (Apple, 100 characters):** baby,pet,care,virtual pet,puppy,kitten,nurture,family,kids,adopt,dress up

**Category:** Games › Family (Google); Games › Simulation, Kids Category (Apple)

**Screenshots (6.7" and 5.5" iPhone, 7" and 10" tablet, Android phone).** Take these in the Web build at 390 px, scaled:

1. a baby in the nursery
2. a cat in its room with a present
3. the signed adoption certificate
4. a little moment with choices
5. the life report
6. Home with four companions

## Age rating answers (IARC and Apple)

These all apply today:

- No violence or scary content, and no mature themes.
- No user-generated content shared with others, and no chat.
- No location sharing.
- No gambling and no simulated gambling. There are no loot boxes: presents are free and earned, and nothing is bought at random.
- Contests, references and drugs: none.

The teen crush storyline is mild, off by default and behind the grown-ups gate. Declare it as none or infrequent mild romance only if the rating form asks.

**Expected rating:** 4+ on Apple and Everyone (E) or PEGI 3 on Google.

## Privacy (from the code, verified)

| Question | Answer | Where in the code |
| --- | --- | --- |
| Data collected | **None** | No analytics, ads or identifiers anywhere in `unity/Assets`. |
| Network requests | **Art downloads only** | `CatWalk.Fetch` downloads the cat and dog motion sheets from `raw.githubusercontent.com` (pinned commits). Nothing is sent but the file request, but GitHub sees the device's IP address. Without a connection, pets keep their front-facing drawings. Bundle the sheets in the build before submission, or declare this. |
| Where saves live | On the device only | `PlayerPrefsHouseholdStore` and `PlayerPrefsBabySaveStore`. |
| Talk time typing | Off by default, gated, **never saved** | Words stay on screen only (see `docs/care-and-growth.md`, Talk time). |
| Third-party SDKs | Unity IAP 5.3.1, which sends nothing to Unity | `unity/Packages/manifest.json` has Unity modules, uGUI, Unity's Mobile Notifications (local only, no push token) and Unity IAP. Its own privacy manifest declares no collected data. **Do not update it past 5.3 without redoing these answers**: from 5.4 on it reports purchases, a user ID and a device ID to Unity. `architecture.test.mjs` holds the version and keeps Unity's services out. |
| Tracking (ATT) | Not used | — |
| Purchases | Through the store only, with restore | `BAIby.Store` (`UnityStoreLink`). Payment happens in Google's or Apple's own sheet; what was bought is remembered on the device. |

- **Apple App Privacy label:** "Data Not Collected".
- **Google Data safety:** "No data collected" and "No data shared". "Data is encrypted in transit" does not apply, because no user data leaves the device (the motion art downloads send none; see Network requests).
- **Privacy policy:** Apple's Kids Category and Google's Families programme both require one, hosted at a public URL. Short draft:

> BAIby does not collect, store on any server, or share any personal information. Your household's progress is
> saved only on this device. The app has no ads, no analytics and no tracking. Optional typing in Talk time is
> never saved. Purchases are handled by Apple or Google; we receive no payment details. Contact: [your support
> email].

## Kids-category checklist

| Requirement | Status |
| --- | --- |
| Parental gate before purchases, restore and external links | **Done.** "Type this number", varied each time. |
| No third-party analytics or ads | **Done.** None in the project. |
| No links out of the app without the gate | **Done.** The only one, **Manage plan** (the store's own page for plans), is in the shop, behind the gate. |
| Notifications optional, local and non-promotional | **Done on Android.** Off by default, at most two a day, local only. iOS delivery is still to do. |
| Non-consumable purchases with Restore | **Built, not yet tried with a real store.** That needs the store accounts and a release build; see below. |
| No paid random items | **Done.** |
| No pressure to buy aimed at children | **Done.** The shop opens only from Home or Grown-ups and is never tied to a need, streak or reaction. |
| Teen crush storyline opt-in | **Done.** Off by default, behind the gate. |
| Privacy policy URL | **To do.** Host the draft above. |
| Support URL and email | **To do.** |

## To build before the first submission

1. **Mobile builds in CI.** Add Android (AAB) and iOS (Xcode project) jobs next to `unity-web-preview.yml`, with:
   - bundle ID (for example `com.<you>.baiby`), version, app icon and splash;
   - portrait only;
   - IL2CPP, ARM64.

   Today's `ProjectSettings` only holds the editor and graphics settings, so the rest must be added.

   Android signing uses a keystore kept as repository secrets. iOS needs an Apple Developer account and a Mac runner, or Unity Build Automation.
2. **Real purchases (`BAIby.Store`).** **Built** and checked against a stand-in for the plugin. What is left is in
   [Setting up the stores](#setting-up-the-stores), and a real purchase can only be tried with a release build from item 1.
3. **Local notifications on mobile.** **Built for Android** (`NurseryPreview.Notifications`): the Mobile Notifications package schedules what `ReminderPlanner` picks, local only, with no push token. iOS needs the same with `iOSNotificationCenter` once the iOS job exists.
4. **Store assets.** Icon at 1024 px, feature graphic at 1024 × 500 (Google), screenshots and a short preview video (optional).
5. **Final check on a real phone:** first launch, an adoption, a day of care, a purchase in the sandbox, restore, and turning reminders on and off.

Items 1 to 3 are engineering, and item 2 is written. **Item 1 is started:** the **Build Android test APK** workflow
(`.github/workflows/unity-android-preview.yml`, `BuildPreview.BuildAndroid`) makes a debug-signed, portrait, IL2CPP
ARM64 APK (`com.baiby.preview`) to install on a phone. The store build still needs a release keystore, an app bundle
(AAB), icons and the iOS job.

## Setting up the stores

Only the owner of the accounts can do this part. Until it is done, a release build's shop says the store can't be reached
and sells nothing.

**Before the products**

1. A Google Play Console account and an Apple Developer account, each with its bank and tax details filled in (Google: the
   payments profile; Apple: the Paid Apps agreement). Without those no store returns a price.
2. The app's permanent ID. Neither store lets it change later, and products belong to it. Test APKs use
   `com.baiby.preview`; pick another one for the real app.
3. Google Play: a signed release build uploaded to a testing track. In-app products can be made only after that.

**The products.** 39 of them, with the same IDs in both stores. An ID can never be changed or used again, not even after the
product is deleted, so copy them exactly. The prices are the planned US ones; the stores work out the local ones, and the
game always shows the store's own price. `StoreIds` makes the IDs from the game's product IDs.

| Product ID | Name | Kind | Price |
| --- | --- | --- | --- |
| `baiby.helper.feeder` | Auto feeder | plan, 1 month | $2.99 |
| `baiby.helper.play` | Ball launcher | plan, 1 month | $2.99 |
| `baiby.helper.tidy` | Tidy robot | plan, 1 month | $2.99 |
| `baiby.helper.rest` | Cosy bed | plan, 1 month | $2.99 |
| `baiby.food.royal_pellets` | Royal pellets, 30 bowls | bag | $1.99 |
| `baiby.food.special_pellets` | Special pellets, 30 bowls | bag | $0.99 |
| `baiby.petwear.hats.party` | Party hats, 4 hats for every pet | once | $1.99 |
| `baiby.petwear.hats.garden` | Garden hats, 4 hats for every pet | once | $1.99 |
| `baiby.petwear.hats.winter` | Winter hats, 4 hats for every pet | once | $1.99 |
| `baiby.petwear.hats.magic` | Magic hats, 4 hats for every pet | once | $1.99 |
| `baiby.tricks.cat.showtime` | Showtime tricks for cats | once | $1.99 |
| `baiby.tricks.dog.showtime` | Showtime tricks for dogs | once | $1.99 |
| `baiby.breedpack.rabbit` | Every rabbit | once | $4.99 |
| `baiby.breed.rabbit.lionhead` | Lionhead | once | $1.99 |
| `baiby.breed.rabbit.angora` | Angora | once | $1.99 |
| `baiby.breed.rabbit.rex` | Rex | once | $1.99 |
| `baiby.breed.rabbit.flemish_giant` | Flemish giant | once | $1.99 |
| `baiby.breed.rabbit.harlequin` | Harlequin | once | $1.99 |
| `baiby.breedpack.hamster` | Every hamster | once | $4.99 |
| `baiby.breed.hamster.teddy_bear` | Teddy bear | once | $1.99 |
| `baiby.breed.hamster.panda` | Panda | once | $1.99 |
| `baiby.breed.hamster.sapphire` | Sapphire | once | $1.99 |
| `baiby.breed.hamster.campbells` | Campbells | once | $1.99 |
| `baiby.breedpack.fish` | Every fish | once | $4.99 |
| `baiby.breed.fish.neon_tetra_school` | Neon tetra school | once | $1.99 |
| `baiby.breed.fish.angelfish` | Angelfish | once | $1.99 |
| `baiby.breed.fish.koi` | Koi | once | $1.99 |
| `baiby.breed.fish.clownfish` | Clownfish | once | $1.99 |
| `baiby.breed.fish.discus` | Discus | once | $1.99 |
| `baiby.look.cozy_knits` | Cozy knits | once | $1.99 |
| `baiby.look.garden_party` | Garden party | once | $1.99 |
| `baiby.petwear.cat.bandanas_bows` | Cat bandanas & bows | once | $1.99 |
| `baiby.home.bighouse` | The Big House | once | $6.99 |
| `baiby.room.cloud_nursery` | Cloud nursery | once | $1.99 |
| `baiby.room.starlight` | Starlight | once | $1.99 |
| `baiby.room.storybook_rooms` | Storybook rooms | once | $2.99 |
| `baiby.home.rooms2` | More rooms | once | $2.99 |
| `baiby.helper.set` | Helper set | plan, 1 month | $5.99 |
| `baiby.supporter.founder` | Founder pack | once | $4.99 |

- **once** is an "in-app product" on Google Play (a one-time product) and a "non-consumable" at Apple.
- **bag** is used up and can be bought again: also an "in-app product" on Google Play, and a "consumable" at Apple. The game
  tells the store once the bowls are saved, and the store then allows the next one.
- **plan** is a subscription. On Google Play give each exactly **one** base plan, monthly and auto-renewing, without offers
  or free trials: the plugin reads only one. At Apple put each plan in a **subscription group of its own**: within one group
  a person can hold only one plan at a time, and buying a second would replace the first.
- A product a store hasn't approved yet, or that is missing there, simply can't be bought: its price stays "…".

**Trying it.** Google Play: add the testers' accounts under **License testing**, and they pay with test cards. Apple: a
sandbox tester. Plans renew every few minutes there. Go through the list in `docs/regression.md` (Real purchases).

**Still to decide or write**

- Apple asks for the plan's name, length and price, and links to the terms and the privacy policy, next to a subscription's
  button and in the listing. The shop shows the first three. **The two links need a public address first** (see the privacy
  policy above).
- **Kids Category.** This page plans for it; decision 12 in `docs/monetization.md` says not at launch. Settle it before
  submitting. The listing text above also says "nothing is random", and Pet Wish is a random draw (free, paid with stars).
- **Unity's own hardware statistics.** The engine is built with its analytics part. The browser build sends Unity nothing (its
  requests were watched for 45 seconds), but a phone build has not been checked. Watch the first release build's traffic, and turn
  "hardware statistics" and "engine diagnostics" off in its settings where the Unity licence allows it. "Data collected: None"
  above depends on it.
- **Refunds on Google Play.** A refund of something bought once is not taken back in the game: Google only tells a server,
  and the game has none. Plans end by themselves. At Apple both are taken back.
