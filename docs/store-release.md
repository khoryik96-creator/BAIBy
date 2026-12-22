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
| Third-party SDKs | None | `unity/Packages/manifest.json` has Unity modules, uGUI and Unity's Mobile Notifications (local only, no push token). |
| Tracking (ATT) | Not used | — |
| Purchases | Through the store only, with restore | See "To build" below; the receipt stays on the device. |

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
| No links out of the app without the gate | **Done.** The app has no external links. |
| Notifications optional, local and non-promotional | **Done on Android.** Off by default, at most two a day, local only. iOS delivery is still to do. |
| Non-consumable purchases with Restore | **Partly done.** Rules and restore are built. The real store connection is not; see below. |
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
2. **Real purchases (`BAIby.Store`).**
   - Unity IAP, pinned to a version that sends no analytics.
   - Products as listed in the grown-ups' shop (`docs/monetization.md`).
   - Restore at launch.
   - "Waiting for a grown-up" for Ask to Buy and Play approvals.

   Today purchases are test unlocks only (`TestEntitlements`, Web and Development builds).
3. **Local notifications on mobile.** **Built for Android** (`NurseryPreview.Notifications`): the Mobile Notifications package schedules what `ReminderPlanner` picks, local only, with no push token. iOS needs the same with `iOSNotificationCenter` once the iOS job exists.
4. **Store assets.** Icon at 1024 px, feature graphic at 1024 × 500 (Google), screenshots and a short preview video (optional).
5. **Final check on a real phone:** first launch, an adoption, a day of care, a purchase in the sandbox, restore, and turning reminders on and off.

Items 1 to 3 are engineering. **Item 1 is started:** the **Build Android test APK** workflow
(`.github/workflows/unity-android-preview.yml`, `BuildPreview.BuildAndroid`) makes a debug-signed, portrait, IL2CPP
ARM64 APK (`com.baiby.preview`) to install on a phone. The store build still needs a release keystore, an app bundle
(AAB), icons and the iOS job.
