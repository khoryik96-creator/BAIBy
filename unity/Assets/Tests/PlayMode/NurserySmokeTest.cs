using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Bootstrap;
using BAIby.Character;
using BAIby.Presentation;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BAIby.Tests
{
    public sealed class NurserySmokeTest
    {
        // These tests raise babies, which the game itself has locked for now.
        [OneTimeSetUp]
        public void OpenBabies() => NurseryStartup.BabiesLocked = false;

        [OneTimeTearDown]
        public void LockBabies() => NurseryStartup.BabiesLocked = true;

        // A sheet covers at most about 55% of a phone's screen (720 units wide), so the baby or the pet stays in view.
        private const float TallestSheet = 860;

        private Scene previousScene;
        private Scene nurseryScene;
        private string saveKey;

        [UnityTest]
        public IEnumerator NurseryAcceptsCareAndRestoresGrowth()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(nurseryScene.path, Is.EqualTo(scenePath + ".unity"));
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var view = NurseryStartup.StartPreview(saveKey);
            yield return null;

            var newborn = Child<SpriteRenderer>(view.gameObject, "Newborn artwork");
            Assert.That(newborn.gameObject.activeInHierarchy && newborn.enabled, Is.True);
            Assert.That(newborn.sprite, Is.Not.Null);
            Assert.That(Child<Text>(view.gameObject, "Choice Heading").text, Is.EqualTo("Who's joining your home?"));
            Tap(view.gameObject, "Adopt a baby");
            Child<InputField>(view.gameObject, "Name").text = "Mia";
            Tap(view.gameObject, "Start raising");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Mia"));
            var originalAge = Child<Text>(view.gameObject, "Age").text;
            var originalFullness = NeedValue(view.gameObject, "Fullness");
            Tap(view.gameObject, "Decor");
            Assert.That(Child<Text>(view.gameObject, "Sage Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(Child<Button>(view.gameObject, "Sage").gameObject));
            Tap(view.gameObject, "Peach");
            Assert.That(Child<Text>(view.gameObject, "Peach Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Sage Selection").gameObject.activeInHierarchy, Is.False);
            Assert.That(Child<Text>(view.gameObject, "Age").text, Is.EqualTo(originalAge));
            Assert.That(NeedValue(view.gameObject, "Fullness"), Is.EqualTo(originalFullness));
            yield return new WaitForSecondsRealtime(0.4f);
            var peach = Child<SpriteRenderer>(view.gameObject, "Nursery illustration theme");
            Assert.That(peach.enabled && peach.sprite != null, Is.True);
            Assert.That(peach.color.a, Is.EqualTo(1f).Within(0.01f));
            Tap(view.gameObject, "Close decor");

            // The routine strip shows today's windows (all free on the first day) only while it ends above the
            // tallest pose at this aspect; otherwise the Routine button in the Care tray stands in for it.
            yield return null;
            var routineStrip = Child<RectTransform>(view.gameObject, "Routine Strip");
            var stripCorners = new Vector3[4];
            routineStrip.GetWorldCorners(stripCorners);
            var poseCeiling = view.GetComponentInChildren<NurseryVisuals>().PoseCeilingScreenY;
            var stripShown = routineStrip.gameObject.activeInHierarchy;
            Assert.That(stripShown, Is.EqualTo(stripCorners[0].y >= poseCeiling), "the strip shows exactly when it clears the baby");
            Assert.That(Child<Button>(view.gameObject, "Open routine").gameObject.activeInHierarchy, Is.True,
                "the Routine tile is always in the Grow tab");
            var routineOpener = stripShown ? "Routine Strip" : "Open routine";
            if (stripShown)
            {
                Assert.That(Child<Image>(view.gameObject, "Routine Breakfast").gameObject.activeInHierarchy, Is.True);
                Assert.That(Child<Image>(view.gameObject, "Routine Wash").gameObject.activeInHierarchy, Is.True);
            }
            else
            {
                Assert.That(Child<Button>(view.gameObject, "Open routine").transform.parent,
                    Is.EqualTo(Child<Button>(view.gameObject, "Preview next day").transform.parent),
                    "the Routine tile sits with Next day in the Grow tab");
            }

            Tap(view.gameObject, routineOpener);
            Assert.That(Child<RectTransform>(view.gameObject, "Routine Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<RectTransform>(view.gameObject, "Routine Panel").rect.height, Is.LessThanOrEqualTo(TallestSheet));
            var saveBeforeStyleChoice = PlayerPrefs.GetString(saveKey);
            Tap(view.gameObject, "Care style Gentle");
            Assert.That(PlayerPrefs.GetString(saveKey), Is.Not.EqualTo(saveBeforeStyleChoice));
            Tap(view.gameObject, "Care style Standard");
            Tap(view.gameObject, "Routine Away Line");
            Tap(view.gameObject, "Away 1 day");
            Assert.That(Child<Button>(view.gameObject, "End away").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Button>(view.gameObject, "Routine Away Line").GetComponentInChildren<Text>().text, Does.StartWith("Away until"));
            Assert.That(Child<Text>(view.gameObject, "Routine Chip State 4").text, Is.EqualTo("Away"), "play is away");
            Tap(view.gameObject, "End away");
            Assert.That(Child<Button>(view.gameObject, "Away 1 day").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Close routine");
            Assert.That(EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(Child<Button>(view.gameObject, routineOpener).gameObject), "closing the routine returns to its opener");
            Assert.That(Child<Text>(view.gameObject, "Age").text, Is.EqualTo(originalAge));
            // Away mode advanced the real clock by a moment; the style checks below compare against this.
            originalFullness = NeedValue(view.gameObject, "Fullness");

            var originalNewborn = newborn.sprite;
            var originalSitter = Child<SpriteRenderer>(view.gameObject, "Sitter artwork").sprite;
            Tap(view.gameObject, "Style");
            Assert.That(Child<Image>(view.gameObject, "Skin Warm Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(Child<Button>(view.gameObject, "Skin Warm").gameObject));
            var saveBeforeStyle = PlayerPrefs.GetString(saveKey);
            Tap(view.gameObject, "Skin Deep");
            Assert.That(Child<Image>(view.gameObject, "Skin Deep Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Image>(view.gameObject, "Skin Warm Selection").gameObject.activeInHierarchy, Is.False);
            Assert.That(PlayerPrefs.GetString(saveKey), Is.Not.EqualTo(saveBeforeStyle));
            Assert.That(newborn.sprite != null && newborn.sprite != originalNewborn, Is.True);
            Assert.That(newborn.sprite.rect.size, Is.EqualTo(originalNewborn.rect.size));
            Tap(view.gameObject, "Style tab Hair");
            Assert.That(Child<RectTransform>(view.gameObject, "Hair Choices").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<RectTransform>(view.gameObject, "Skin Choices").gameObject.activeInHierarchy, Is.False);
            Tap(view.gameObject, "Hair Honey");
            Tap(view.gameObject, "Style tab Cut");
            Tap(view.gameObject, "Cut Coils");
            Tap(view.gameObject, "Style tab Outfit");
            // The Midnight outfit is earned with a 7-day care rhythm: its badge says so and a tap only explains.
            Assert.That(Child<Text>(view.gameObject, "Outfit Midnight Badge Label").text, Is.EqualTo("7 days"));
            var saveBeforeEarned = PlayerPrefs.GetString(saveKey);
            Tap(view.gameObject, "Outfit Midnight");
            Assert.That(Child<Text>(view.gameObject, "Style Feedback").text, Does.Contain("7-day care rhythm"));
            Assert.That(Child<Image>(view.gameObject, "Outfit Midnight Selection").gameObject.activeInHierarchy, Is.False);
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(saveBeforeEarned));
            Tap(view.gameObject, "Outfit Terracotta");
            Tap(view.gameObject, "Style tab Hat");
            Assert.That(Child<Text>(view.gameObject, "Hat Daisy clip Badge Label").text, Is.EqualTo("3 days"));
            Tap(view.gameObject, "Hat Bear beanie");
            Assert.That(Child<Image>(view.gameObject, "Hat Bear beanie Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Image>(view.gameObject, "Hat None Selection").gameObject.activeInHierarchy, Is.False);
            Assert.That(Child<Text>(view.gameObject, "Age").text, Is.EqualTo(originalAge));
            Assert.That(NeedValue(view.gameObject, "Fullness"), Is.EqualTo(originalFullness));
            Assert.That(Child<Text>(view.gameObject, "Style Feedback").text, Is.Empty);
            // Every change shows on the baby, so the style sheet leaves the upper part of the screen to it.
            Assert.That(Child<RectTransform>(view.gameObject, "Style Panel").rect.height, Is.LessThanOrEqualTo(TallestSheet));
            Tap(view.gameObject, "Close style");
            Assert.That(EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(Child<Button>(view.gameObject, "Style").gameObject));
            Assert.That(Child<Button>(view.gameObject, "A new sound").gameObject.activeInHierarchy, Is.False);
            Tap(view.gameObject, "Feed");
            Assert.That(Child<Button>(view.gameObject, "Mashed banana").interactable, Is.False);
            Assert.That(Child<Button>(view.gameObject, "Soft oats").interactable, Is.False);
            Assert.That(Child<Text>(view.gameObject, "Mashed banana Availability").text, Does.Contain("crawler stage"));
            Tap(view.gameObject, "Milk");
            Assert.That(Child<Text>(view.gameObject, "Feeding Feedback").text, Does.Contain("satisfied after their milk"));
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Nursery milk").enabled, Is.True);
            Tap(view.gameObject, "Close feeding");
            Tap(view.gameObject, "Soothe");
            Assert.That(Reaction(view.gameObject), Does.Contain("relaxes"));
            var initialEnergy = NeedValue(view.gameObject, "Energy");
            Tap(view.gameObject, "Play with rattle");
            Assert.That(Reaction(view.gameObject), Does.Contain("follows the rattle"));
            Tap(view.gameObject, "Play with plush");
            Assert.That(Reaction(view.gameObject), Does.Contain("follows the plush"));
            Assert.That(LovesPlush(view.gameObject), Is.False);
            Tap(view.gameObject, "Play with plush");
            Assert.That(LovesPlush(view.gameObject), Is.True);
            // Three journal photos a day, of the moment: the baby has just been playing.
            var saveBeforePhotos = PlayerPrefs.GetString(saveKey);
            Tap(view.gameObject, "Take a photo");
            Assert.That(Reaction(view.gameObject), Does.Contain("A photo of Mia playing is in the journal"));
            Assert.That(PlayerPrefs.GetString(saveKey), Is.Not.EqualTo(saveBeforePhotos));
            Tap(view.gameObject, "Take a photo");
            Tap(view.gameObject, "Take a photo");
            Assert.That(Reaction(view.gameObject), Does.Contain("That's today's three"));
            Assert.That(Child<Button>(view.gameObject, "Take a photo").GetComponentInChildren<Text>().text, Is.EqualTo("Photos done"));
            Assert.That(SavedPhotos(saveKey), Is.EqualTo(3));
            Tap(view.gameObject, "Take a photo");
            Assert.That(Reaction(view.gameObject), Does.Contain("More tomorrow"));
            Assert.That(SavedPhotos(saveKey), Is.EqualTo(3), "a fourth photo saves nothing");
            Tap(view.gameObject, "Development");
            Assert.That(Child<Text>(view.gameObject, "Development Age").text, Does.Contain("Newborn"));
            Assert.That(Child<Button>(view.gameObject, "Stack blocks").interactable, Is.False);
            Assert.That(Child<Text>(view.gameObject, "Blocks Availability").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Rhythm Value").text, Is.EqualTo("0 days"));
            Assert.That(GrowthStep(view.gameObject, 0, "Note"), Does.StartWith("~"), "about how long until the next step");
            var saveBeforeReport = PlayerPrefs.GetString(saveKey);
            Tap(view.gameObject, "Baby report");
            Assert.That(Child<Text>(view.gameObject, "Report Sitting").text, Does.StartWith("Likely"));
            Assert.That(Child<Text>(view.gameObject, "Report Moving").text, Does.StartWith("Moving · "));
            Assert.That(Child<Text>(view.gameObject, "Report Growth Chart").text, Does.StartWith("Growth chart · "));
            Assert.That(Child<Text>(view.gameObject, "Report Crawling").text, Is.EqualTo("Locked"));
            Assert.That(Child<Text>(view.gameObject, "Report Walking").text, Is.EqualTo("Locked"));
            Assert.That(Child<Text>(view.gameObject, "Report Favorite Toy").text, Does.Contain("Plush"));
            Tap(view.gameObject, "Close baby report");
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(saveBeforeReport));
            Assert.That(EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(Child<Button>(view.gameObject, "Baby report").gameObject));
            var connection = Child<Text>(view.gameObject, "Bond Value");
            var previousConnection = connection.text;
            Tap(view.gameObject, "Read a story");
            Assert.That(Child<Text>(view.gameObject, "Development Feedback").text, Does.Contain("as you read together"));
            Assert.That(connection.text, Is.Not.EqualTo(previousConnection));

            // The journal opens from Growth: the arrival is the first moment, the sticker shelf waits for 3 days.
            Tap(view.gameObject, "Journal");
            Assert.That(Child<RectTransform>(view.gameObject, "Journal Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Journal Heading").text, Is.EqualTo("Mia's journal"));
            Assert.That(Child<Text>(view.gameObject, "Journal Summary").text, Does.Contain("Rhythm 0 days"));
            Assert.That(JournalRow(view.gameObject, 1), Is.EqualTo("Day 1 · Playtime"));
            var photo = Child<RectTransform>(view.gameObject, "Journal Row 1").Find("Journal Row Disc/Journal Row Photo")
                .GetComponent<Image>();
            Assert.That(photo.gameObject.activeSelf && photo.sprite != null, Is.True, "a photo is drawn from the pose art");
            Assert.That(JournalRow(view.gameObject, 4), Does.Contain("Mia came home"));
            Tap(view.gameObject, "Journal tab Stickers");
            Assert.That(JournalRow(view.gameObject, 1), Is.EqualTo("Next sticker at 3 days"));
            Tap(view.gameObject, "Journal tab Hard days");
            Assert.That(JournalRow(view.gameObject, 1), Is.EqualTo("No hard days so far"));
            Assert.That(Child<RectTransform>(view.gameObject, "Journal Panel").rect.height, Is.LessThanOrEqualTo(TallestSheet));
            Tap(view.gameObject, "Close journal");
            Assert.That(Child<RectTransform>(view.gameObject, "Development Panel").gameObject.activeInHierarchy, Is.True,
                "Done goes back to Growth");
            var connectionAfterStory = connection.text;
            yield return new WaitForSecondsRealtime(0.15f);
            var storybook = Child<SpriteRenderer>(view.gameObject, "Nursery storybook");
            Assert.That(storybook.enabled, Is.True);
            Assert.That(storybook.sprite, Is.Not.Null);
            Tap(view.gameObject, "Done");

            yield return BarsSettle();
            var afterPlay = NeedValue(view.gameObject, "Energy");
            Assert.That(afterPlay, Is.LessThan(initialEnergy));
            Tap(view.gameObject, "Rest");
            Assert.That(Reaction(view.gameObject), Does.Contain("woke up rested"));
            yield return BarsSettle();
            Assert.That(NeedValue(view.gameObject, "Energy"), Is.GreaterThan(afterPlay));

            var initialHealth = NeedValue(view.gameObject, "Health");
            var initialCleanliness = NeedValue(view.gameObject, "Cleanliness");
            NextDay(view.gameObject);
            yield return BarsSettle();
            var beforeBath = NeedValue(view.gameObject, "Cleanliness");
            Assert.That(beforeBath, Is.LessThan(initialCleanliness));
            Assert.That(Reaction(view.gameObject), Does.Contain("could use a fresh diaper"));
            var comfortBeforeBath = NeedValue(view.gameObject, "Comfort");
            var energyBeforeBath = NeedValue(view.gameObject, "Energy");
            Tap(view.gameObject, "Wash up");
            Assert.That(Child<Text>(view.gameObject, "Bath time Effects").text, Does.Contain("Comfort +30"));
            Tap(view.gameObject, "Bath time");
            Assert.That(Reaction(view.gameObject), Does.Contain("splashed in the bath"));
            yield return new WaitForSecondsRealtime(0.5f);
            var bath = Child<SpriteRenderer>(view.gameObject, "Nursery bath basket");
            Assert.That(bath.enabled && bath.sprite != null, Is.True);
            yield return BarsSettle();
            var beforeChange = NeedValue(view.gameObject, "Cleanliness");
            Assert.That(beforeChange, Is.EqualTo(Mathf.Min(1f, beforeBath + 0.45f)).Within(0.01f));
            Assert.That(NeedValue(view.gameObject, "Comfort"),
                Is.EqualTo(Mathf.Min(1f, comfortBeforeBath + 0.30f)).Within(0.01f));
            Assert.That(NeedValue(view.gameObject, "Energy"),
                Is.EqualTo(Mathf.Max(0f, energyBeforeBath - 0.08f)).Within(0.01f));

            var saveBeforeCancel = PlayerPrefs.GetString(saveKey);
            Tap(view.gameObject, "Wash up");
            Tap(view.gameObject, "Change diaper");
            yield return null;
            Wipe(view.gameObject, "Diaper spot 1", "Diaper spot 1");
            Assert.That(Child<Button>(view.gameObject, "Finish diaper").interactable, Is.False);
            Tap(view.gameObject, "Cancel diaper");
            Assert.That(NeedValue(view.gameObject, "Cleanliness"), Is.EqualTo(beforeChange));
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(saveBeforeCancel));
            Assert.That(EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(Child<Button>(view.gameObject, "Change diaper").gameObject));
            Tap(view.gameObject, "Close hygiene");

            Tap(view.gameObject, "Wash up");
            Tap(view.gameObject, "Change diaper");
            var saveBeforeQuickChange = PlayerPrefs.GetString(saveKey);
            Tap(view.gameObject, "Quick change");
            Assert.That(PlayerPrefs.GetString(saveKey + ".backup"), Is.EqualTo(saveBeforeQuickChange));
            Assert.That(Reaction(view.gameObject), Does.Contain("is clean and dry"));
            yield return new WaitForSecondsRealtime(0.35f);
            var diaper = Child<SpriteRenderer>(view.gameObject, "Nursery fresh diaper");
            Assert.That(diaper.enabled, Is.True);
            Assert.That(diaper.sprite, Is.Not.Null);
            yield return BarsSettle();
            Assert.That(NeedValue(view.gameObject, "Cleanliness"), Is.GreaterThan(beforeChange));

            // Readiness sets the day: never before 0.8x the nominal day 3, always by 1.4x.
            Assert.That(PreviewUntil(view.gameObject, "Early sitter", 4), Is.InRange(3, 5));
            Assert.That(Reaction(view.gameObject), Does.Contain("can sit up now"));
            Tap(view.gameObject, "A new sound");
            Assert.That(Child<Text>(view.gameObject, "New Sound Scene").text, Does.Contain("window"));
            Assert.That(Child<Text>(view.gameObject, "Comfort them Effects").text, Does.Contain("Comfort +16"));
            Assert.That(Child<Text>(view.gameObject, "Explore together Effects").text, Does.Contain("Bond +5"));
            yield return new WaitForSecondsRealtime(0.45f);
            var chime = Child<SpriteRenderer>(view.gameObject, "Nursery chime");
            Assert.That(chime.enabled, Is.True);
            Assert.That(chime.sprite, Is.Not.Null);
            Tap(view.gameObject, "Later");
            Assert.That(Child<Button>(view.gameObject, "A new sound").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Feed");
            Assert.That(Child<Button>(view.gameObject, "Milk").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Close feeding");
            yield return BarsSettle();
            var healthBeforeReload = NeedValue(view.gameObject, "Health");
            Assert.That(healthBeforeReload, Is.LessThan(initialHealth));
            Tap(view.gameObject, "Wash up");
            Tap(view.gameObject, "Change diaper");
            yield return null;
            var saveBeforeWiping = PlayerPrefs.GetString(saveKey);
            Assert.That(Child<Button>(view.gameObject, "Finish diaper").interactable, Is.False);
            Wipe(view.gameObject, "Diaper spot 1", "Diaper spot 2");
            Wipe(view.gameObject, "Diaper spot 3", "Diaper spot 3");
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(saveBeforeWiping));
            Tap(view.gameObject, "Finish diaper");
            Assert.That(PlayerPrefs.GetString(saveKey + ".backup"), Is.EqualTo(saveBeforeWiping));
            yield return BarsSettle();
            var cleanlinessBeforeReload = NeedValue(view.gameObject, "Cleanliness");
            var energyBeforeReload = NeedValue(view.gameObject, "Energy");
            UnityEngine.Object.Destroy(view.gameObject);
            yield return null;

            var restored = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Mia"));
            Assert.That(Child<Text>(restored.gameObject, "Age").text, Does.Contain("Early sitter"));
            Tap(restored.gameObject, "Decor");
            Assert.That(Child<Text>(restored.gameObject, "Peach Selection").gameObject.activeInHierarchy, Is.True);
            Tap(restored.gameObject, "Close decor");
            Tap(restored.gameObject, "Style");
            Assert.That(Child<Image>(restored.gameObject, "Skin Deep Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Image>(restored.gameObject, "Skin Warm Selection").gameObject.activeSelf, Is.False);
            Assert.That(Child<Image>(restored.gameObject, "Hair Honey Selection").gameObject.activeSelf, Is.True);
            Assert.That(Child<Image>(restored.gameObject, "Cut Coils Selection").gameObject.activeSelf, Is.True);
            Assert.That(Child<Image>(restored.gameObject, "Outfit Terracotta Selection").gameObject.activeSelf, Is.True);
            Assert.That(Child<Image>(restored.gameObject, "Hat Bear beanie Selection").gameObject.activeSelf, Is.True);
            var restoredSitter = Child<SpriteRenderer>(restored.gameObject, "Sitter artwork");
            Assert.That(restoredSitter.sprite != null && restoredSitter.sprite != originalSitter, Is.True);
            Assert.That(restoredSitter.sprite.rect.size, Is.EqualTo(originalSitter.rect.size));
            // Hidden poses (the newborn, for a sitter) are built when they are first shown; until then
            // they keep art of the same size.
            Assert.That(Child<SpriteRenderer>(restored.gameObject, "Newborn artwork").sprite.rect.size,
                Is.EqualTo(originalNewborn.rect.size));
            Tap(restored.gameObject, "Close style");
            Assert.That(NeedValue(restored.gameObject, "Energy"), Is.EqualTo(energyBeforeReload).Within(0.01f));
            Assert.That(NeedValue(restored.gameObject, "Health"), Is.EqualTo(healthBeforeReload).Within(0.01f));
            Assert.That(NeedValue(restored.gameObject, "Cleanliness"), Is.EqualTo(cleanlinessBeforeReload).Within(0.01f));
            Tap(restored.gameObject, "Development");
            Assert.That(Child<Text>(restored.gameObject, "Development Age").text, Does.Contain("Early sitter"));
            Assert.That(Child<Text>(restored.gameObject, "Rhythm Value").text, Does.Contain("day"));
            Assert.That(Child<Text>(restored.gameObject, "Bond Value").text, Is.EqualTo(connectionAfterStory));
            // A sitter's journal has the milestone, celebrated on the day it came.
            Tap(restored.gameObject, "Journal");
            Assert.That(string.Join(" | ", Enumerable.Range(1, 4).Select(row => JournalRow(restored.gameObject, row))),
                Does.Contain("Sat up for the first time"));
            Tap(restored.gameObject, "Close journal");
            Tap(restored.gameObject, "Done");
            Assert.That(LovesPlush(restored.gameObject), Is.True);
            Tap(restored.gameObject, "Play with plush");
            Assert.That(Reaction(restored.gameObject), Does.Contain("reaches for the plush"));
            Tap(restored.gameObject, "A new sound");
            Tap(restored.gameObject, "Explore together");
            Assert.That(Reaction(restored.gameObject), Does.Contain("explore the sound together"));
            Assert.That(Child<Button>(restored.gameObject, "A new sound").gameObject.activeInHierarchy, Is.False);

            Assert.That(PreviewUntil(restored.gameObject, "Crawler", 8), Is.InRange(6, 10));
            Assert.That(Reaction(restored.gameObject), Does.Contain("can crawl now"));
            yield return new WaitForSecondsRealtime(0.95f);
            var crawling = Child<SpriteRenderer>(restored.gameObject, "Crawler artwork");
            Assert.That(crawling.gameObject.activeInHierarchy && crawling.enabled, Is.True);
            Assert.That(crawling.sprite, Is.Not.Null);
            Tap(restored.gameObject, "Feed");
            var beforeBananaComfort = NeedValue(restored.gameObject, "Comfort");
            Tap(restored.gameObject, "Mashed banana");
            Assert.That(Child<Text>(restored.gameObject, "Feeding Feedback").text, Does.Contain("mashed banana"));
            Assert.That(NeedValue(restored.gameObject, "Comfort"), Is.GreaterThan(beforeBananaComfort));
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(Child<SpriteRenderer>(restored.gameObject, "Nursery banana").enabled, Is.True);

            var beforeOatsFullness = NeedValue(restored.gameObject, "Fullness");
            Tap(restored.gameObject, "Soft oats");
            Assert.That(Child<Text>(restored.gameObject, "Feeding Feedback").text, Does.Contain("soft oats"));
            Assert.That(NeedValue(restored.gameObject, "Fullness"), Is.GreaterThan(beforeOatsFullness));
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(Child<SpriteRenderer>(restored.gameObject, "Nursery oats").enabled, Is.True);
            Tap(restored.gameObject, "Close feeding");

            // The rattle from here: a toy bores the baby the fourth time in a few hours, and preview days don't move the clock.
            Tap(restored.gameObject, "Play with rattle");
            Assert.That(Reaction(restored.gameObject), Does.Contain("crawls toward the rattle"));

            UnityEngine.Object.Destroy(restored.gameObject);
            yield return null;
            var crawler = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Assert.That(Child<Text>(crawler.gameObject, "Age").text, Does.Contain("Crawler"));
            Assert.That(Child<Button>(crawler.gameObject, "A new sound").gameObject.activeInHierarchy, Is.False);
            Tap(crawler.gameObject, "Decor");
            Assert.That(Child<Text>(crawler.gameObject, "Peach Selection").gameObject.activeInHierarchy, Is.True);
            Tap(crawler.gameObject, "Sage");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(Child<SpriteRenderer>(crawler.gameObject, "Nursery illustration").enabled, Is.True);
            Assert.That(Child<SpriteRenderer>(crawler.gameObject, "Nursery illustration theme").enabled, Is.False);
            Tap(crawler.gameObject, "Close decor");

            Assert.That(PreviewUntil(crawler.gameObject, "Early walker", 14), Is.InRange(12, 20));
            Assert.That(Reaction(crawler.gameObject), Does.Contain("can take a few steps now"));
            yield return new WaitForSecondsRealtime(0.55f);
            var walking = Child<SpriteRenderer>(crawler.gameObject, "Walker artwork");
            Assert.That(walking.enabled && walking.sprite != null, Is.True);
            Tap(crawler.gameObject, "Play with rattle");
            Assert.That(Reaction(crawler.gameObject), Does.Contain("takes a few steps toward the rattle"));

            Tap(crawler.gameObject, "Development");
            Assert.That(Child<Text>(crawler.gameObject, "Towers Value").text, Is.EqualTo("0"));
            var beforeBlocks = PlayerPrefs.GetString(saveKey);
            Tap(crawler.gameObject, "Stack blocks");
            Tap(crawler.gameObject, "Small block");
            Assert.That(Child<Text>(crawler.gameObject, "Blocks Feedback").text, Does.Contain("large block next"));
            Assert.That(Child<Button>(crawler.gameObject, "Finish blocks").interactable, Is.False);
            Tap(crawler.gameObject, "Large block");
            Tap(crawler.gameObject, "Cancel blocks");
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(beforeBlocks));
            Assert.That(Child<Text>(crawler.gameObject, "Towers Value").text, Is.EqualTo("0"));

            Tap(crawler.gameObject, "Stack blocks");
            Assert.That(Child<RectTransform>(crawler.gameObject, "Large tower layer").gameObject.activeSelf, Is.False);
            Tap(crawler.gameObject, "Large block");
            Tap(crawler.gameObject, "Medium block");
            Tap(crawler.gameObject, "Small block");
            Assert.That(Child<RectTransform>(crawler.gameObject, "Small tower layer").gameObject.activeInHierarchy, Is.True);
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(beforeBlocks));
            Tap(crawler.gameObject, "Finish blocks");
            Assert.That(PlayerPrefs.GetString(saveKey + ".backup"), Is.EqualTo(beforeBlocks));
            Assert.That(Child<Text>(crawler.gameObject, "Towers Value").text, Is.EqualTo("1"));
            Assert.That(Child<Text>(crawler.gameObject, "Development Feedback").text, Does.Contain("block tower"));
            yield return new WaitForSecondsRealtime(0.45f);
            Assert.That(Child<SpriteRenderer>(crawler.gameObject, "Nursery block tower").enabled, Is.True);

            UnityEngine.Object.Destroy(crawler.gameObject);
            yield return null;
            var walker = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Assert.That(Child<Text>(walker.gameObject, "Age").text, Does.Contain("Early walker"));
            Tap(walker.gameObject, "Play with plush");
            Assert.That(Reaction(walker.gameObject), Does.Contain("a little bored of that"), "the plush for the fourth time");
            Tap(walker.gameObject, "Development");
            Assert.That(Child<Text>(walker.gameObject, "Towers Value").text, Is.EqualTo("1"));
            Tap(walker.gameObject, "Read a story");
            var expectedBond = Child<Text>(walker.gameObject, "Bond Value").text;
            Tap(walker.gameObject, "Baby report");
            Assert.That(Child<Text>(walker.gameObject, "Report Sitting").text, Is.EqualTo("Unlocked"));
            Assert.That(Child<Text>(walker.gameObject, "Report Crawling").text, Is.EqualTo("Unlocked"));
            Assert.That(Child<Text>(walker.gameObject, "Report Walking").text, Is.EqualTo("Unlocked"));
            Assert.That(Child<Text>(walker.gameObject, "Report Favorite Toy").text, Does.Contain("Plush"));
            Assert.That(Child<Text>(walker.gameObject, "Report Stories").text, Does.Contain("Enjoys story time"));
            Assert.That(Child<Text>(walker.gameObject, "Report Stories").text, Does.Contain("2 stories read"));
            Assert.That(Child<Text>(walker.gameObject, "Report Blocks").text, Is.EqualTo("Towers built · 1"));
            Assert.That(Child<Text>(walker.gameObject, "Report Bond Value").text, Is.EqualTo(expectedBond + " / 100"));
            Tap(walker.gameObject, "Close baby report");
        }

        // Care slice 3 on a fake clock: preview days without care leave Health low, so the baby is under the weather;
        // 15 minutes later in the same visit it is sick; Dr. Lee's visit starts Recovering; two medicine doses in two
        // meal windows make the baby well again.
        [UnityTest]
        public IEnumerator SickBabySeesTheDoctorAndRecoversWithMedicine()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 6, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Adopt(view.gameObject, "Mia");
            Assert.That(Child<Image>(view.gameObject, "Condition Chip").gameObject.activeInHierarchy, Is.False);
            Assert.That(Child<Button>(view.gameObject, "Doctor").gameObject.activeInHierarchy, Is.False);

            for (var day = 1; day <= 4; day++)
            {
                clock = clock.AddMinutes(1);
                NextDay(view.gameObject);
            }

            Assert.That(Child<Text>(view.gameObject, "Condition Chip Label").text, Is.EqualTo("Under the weather"));
            Assert.That(Child<Image>(view.gameObject, "Condition Chip").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Health Action Caption").text, Is.EqualTo("Free visit"));
            Assert.That(Child<Button>(view.gameObject, "Doctor").transform.parent.name, Is.EqualTo("Care Actions"),
                "a Doctor tile joins the care tiles");
            Assert.That(CareTiles(view.gameObject), Is.EqualTo(5));
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Baby health ground").enabled, Is.False,
                "the chip says it, and nothing floats by the baby yet");

            // Fifteen minutes into the visit, Health below 30 makes the baby sick.
            clock = clock.AddMinutes(21);
            Tap(view.gameObject, "Soothe");
            Assert.That(Child<Text>(view.gameObject, "Condition Chip Label").text, Is.EqualTo("Sick — needs the doctor"));
            Tap(view.gameObject, "Play with rattle");
            Assert.That(Reaction(view.gameObject), Does.Contain("too poorly"));
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Health blanket").enabled, Is.True);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Baby health thermometer").enabled, Is.True);

            Tap(view.gameObject, "Doctor");
            Assert.That(Child<RectTransform>(view.gameObject, "Doctor Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<RectTransform>(view.gameObject, "Doctor Panel").rect.height, Is.LessThanOrEqualTo(TallestSheet));
            Assert.That(Child<Text>(view.gameObject, "Doctor Scene").text, Does.Contain("resting in bed"));
            Tap(view.gameObject, "Visit doctor");
            Assert.That(Child<Text>(view.gameObject, "Doctor Scene").text, Does.Contain("needs rest and medicine"));
            Assert.That(Child<Button>(view.gameObject, "Visit doctor").gameObject.activeInHierarchy, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(Child<Button>(view.gameObject, "Close doctor").gameObject));
            Assert.That(Child<Text>(view.gameObject, "Condition Chip Label").text, Is.EqualTo("Recovering · medicine 0 of 2"));
            Tap(view.gameObject, "Close doctor");
            var medicine = Child<Button>(view.gameObject, "Medicine");
            Assert.That(medicine.interactable, Is.True, "medicine can be given at any time, one dose per meal");
            Assert.That(Child<Text>(view.gameObject, "Health Action Caption").text, Is.EqualTo("Ready now"));

            clock = new DateTimeOffset(2026, 3, 2, 7, 30, 0, TimeSpan.Zero);
            Tap(view.gameObject, "Feed");
            Tap(view.gameObject, "Milk");
            Tap(view.gameObject, "Close feeding");
            Tap(view.gameObject, "Medicine");
            Assert.That(Reaction(view.gameObject), Does.Contain("Dose 1 of 2"));
            Assert.That(Child<Text>(view.gameObject, "Condition Chip Label").text, Is.EqualTo("Recovering · medicine 1 of 2"));
            Tap(view.gameObject, "Medicine");
            Assert.That(Reaction(view.gameObject), Does.Contain("already had medicine with this meal"), "one dose per meal");

            UnityEngine.Object.Destroy(view.gameObject);
            yield return null;
            var restored = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Assert.That(Child<Text>(restored.gameObject, "Condition Chip Label").text,
                Is.EqualTo("Recovering · medicine 1 of 2"), "recovery survives a reload");

            clock = new DateTimeOffset(2026, 3, 2, 14, 30, 0, TimeSpan.Zero);
            Tap(restored.gameObject, "Soothe");
            Tap(restored.gameObject, "Medicine");
            Assert.That(Reaction(restored.gameObject), Does.Contain("Well again"));
            Assert.That(Child<Image>(restored.gameObject, "Condition Chip").gameObject.activeInHierarchy, Is.False);
            Assert.That(Child<Button>(restored.gameObject, "Medicine").gameObject.activeInHierarchy, Is.False);
            Assert.That(CareTiles(restored.gameObject), Is.EqualTo(4), "well again, the care tiles are back to four");
        }

        [UnityTest]
        public IEnumerator HouseholdAdoptsSwitchesAndRestoresBothBabies()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var view = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Assert.That(Child<Button>(view.gameObject, "Back to home").gameObject.activeInHierarchy, Is.False);
            Assert.That(Child<Button>(view.gameObject, "Choice back to home").gameObject.activeInHierarchy, Is.False);
            Tap(view.gameObject, "Adopt a baby");
            Child<InputField>(view.gameObject, "Name").text = "Mia";
            Tap(view.gameObject, "Start raising");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Mia"));
            Assert.That(PlayerPrefs.HasKey(saveKey), Is.True, "the first baby is slot 1, the original save key");
            Assert.That(PlayerPrefs.HasKey(saveKey + ".household"), Is.True);
            Assert.That(Child<Button>(view.gameObject, "Home").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Button>(view.gameObject, "Switch companion").gameObject.activeInHierarchy, Is.False);
            Tap(view.gameObject, "Decor");
            Tap(view.gameObject, "Peach");
            Tap(view.gameObject, "Close decor");
            Assert.That(Child<Button>(view.gameObject, "Home").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Play with plush");
            Tap(view.gameObject, "Play with plush");
            Assert.That(LovesPlush(view.gameObject), Is.True);
            yield return BarsSettle();
            var miaEnergy = NeedValue(view.gameObject, "Energy");
            var miaSave = PlayerPrefs.GetString(saveKey);

            Tap(view.gameObject, "Home");
            Assert.That(Child<RectTransform>(view.gameObject, "Home Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<RectTransform>(view.gameObject, "Header").gameObject.activeInHierarchy, Is.False);
            Assert.That(Child<Image>(view.gameObject, "Home card Mia Portrait Face").sprite, Is.Not.Null);
            Assert.That(Child<Text>(view.gameObject, "Home mood").text, Is.Not.Empty);
            Assert.That(Child<Image>(view.gameObject, "Home card Mia Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<RectTransform>(view.gameObject, "Home full").gameObject.activeInHierarchy, Is.False);
            Tap(view.gameObject, "+ Adopt");
            Tap(view.gameObject, "Adopt a baby");
            Assert.That(Child<Button>(view.gameObject, "Back to home").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<InputField>(view.gameObject, "Name").text, Is.Empty);
            Child<InputField>(view.gameObject, "Name").text = "Leo";
            Tap(view.gameObject, "Start raising");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Leo"));
            Assert.That(PlayerPrefs.HasKey(saveKey + ".slot2"), Is.True);
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(miaSave), "adopting a second baby leaves slot 1 alone");
            Assert.That(LovesPlush(view.gameObject), Is.False);
            Assert.That(Child<Text>(view.gameObject, "Age").text, Does.Contain("Newborn"));
            Tap(view.gameObject, "Decor");
            Assert.That(Child<Text>(view.gameObject, "Sage Selection").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Close decor");
            Assert.That(SwitchLabel(view.gameObject), Is.EqualTo("Switch to Mia"));
            Assert.That(NeedValue(view.gameObject, "Energy"), Is.GreaterThan(miaEnergy + 0.02f), "Leo has not played yet");

            Tap(view.gameObject, "Switch companion");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Mia"));
            Assert.That(NeedValue(view.gameObject, "Energy"), Is.EqualTo(miaEnergy).Within(0.02f),
                "the bars show the next one's needs at once");
            Assert.That(LovesPlush(view.gameObject), Is.True);
            Tap(view.gameObject, "Decor");
            Assert.That(Child<Text>(view.gameObject, "Peach Selection").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Close decor");
            Tap(view.gameObject, "Home");
            Assert.That(Child<RectTransform>(view.gameObject, "Home full").gameObject.activeInHierarchy, Is.True);
            Assert.That(HasButton(view.gameObject, "+ Adopt"), Is.False, "capacity 2 hides adoption");
            Tap(view.gameObject, "Home card Leo");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Leo"));
            UnityEngine.Object.Destroy(view.gameObject);
            yield return null;

            var restored = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Leo"), "the active companion persists");
            Assert.That(LovesPlush(restored.gameObject), Is.False);
            Assert.That(SwitchLabel(restored.gameObject), Is.EqualTo("Switch to Mia"));
            Tap(restored.gameObject, "Switch companion");
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Mia"));
            Assert.That(LovesPlush(restored.gameObject), Is.True);
            Tap(restored.gameObject, "Decor");
            Assert.That(Child<Text>(restored.gameObject, "Peach Selection").gameObject.activeInHierarchy, Is.True);
            Tap(restored.gameObject, "Close decor");

            Tap(restored.gameObject, "Home");
            Goodbye(restored.gameObject, "Leo");
            Assert.That(Child<RectTransform>(restored.gameObject, "Goodbye Panel").gameObject.activeInHierarchy, Is.True);
            Tap(restored.gameObject, "Keep companion");
            Assert.That(PlayerPrefs.HasKey(saveKey + ".slot2"), Is.True, "keeping a companion changes nothing");
            Goodbye(restored.gameObject, "Leo");
            Tap(restored.gameObject, "Continue goodbye");
            Assert.That(PlayerPrefs.HasKey(saveKey + ".slot2"), Is.True, "goodbye needs a second confirmation");
            Tap(restored.gameObject, "Confirm goodbye");
            Assert.That(PlayerPrefs.HasKey(saveKey + ".slot2"), Is.False);
            Assert.That(Child<RectTransform>(restored.gameObject, "Home Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(HasButton(restored.gameObject, "Home card Leo"), Is.False);
            Assert.That(HasButton(restored.gameObject, "+ Adopt"), Is.True, "goodbye frees a room");
            Assert.That(Child<Image>(restored.gameObject, "Keepsake Leo Portrait Face").sprite, Is.Not.Null, "a keepsake stays");
            Tap(restored.gameObject, "Home card Mia");
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Mia"));
            Assert.That(Child<Button>(restored.gameObject, "Switch companion").gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator ExtraRoomsRestAndRestoreThroughThePlaytestToggle()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var view = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Adopt(view.gameObject, "Mia");
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "+ Adopt");
            Adopt(view.gameObject, "Leo");
            Tap(view.gameObject, "Home");
            Assert.That(Child<RectTransform>(view.gameObject, "Home full").gameObject.activeInHierarchy, Is.True);

            // The More rooms link sits behind the parental gate, which accepts only the right number.
            Tap(view.gameObject, "More rooms");
            Assert.That(Child<RectTransform>(view.gameObject, "Parental Gate Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Button>(view.gameObject, "Page Shade").gameObject.activeInHierarchy, Is.True, "Home waits behind a shade");
            var firstPrompt = Child<Text>(view.gameObject, "Gate Prompt").text;
            Assert.That(ParentalGate.AnswerFor(firstPrompt), Is.Not.Null);
            Child<InputField>(view.gameObject, "Gate Answer").text = "0";
            Tap(view.gameObject, "Gate continue");
            Assert.That(Child<RectTransform>(view.gameObject, "Parental Gate Panel").gameObject.activeInHierarchy, Is.True,
                "a wrong answer keeps the gate closed");
            Assert.That(Child<Text>(view.gameObject, "Gate Feedback").text, Is.Not.Empty);
            Assert.That(Child<Text>(view.gameObject, "Gate Prompt").text, Is.Not.EqualTo(firstPrompt), "a wrong answer draws a new number");
            var shownPrompt = Child<Text>(view.gameObject, "Gate Prompt").text;
            Tap(view.gameObject, "Gate cancel");
            Assert.That(Child<RectTransform>(view.gameObject, "Home Panel").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "More rooms");
            Assert.That(Child<Text>(view.gameObject, "Gate Prompt").text, Is.Not.EqualTo(shownPrompt),
                "reopening the gate never repeats the number last shown");
            PassGate(view.gameObject);
            Assert.That(Child<RectTransform>(view.gameObject, "More Rooms Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(ToggleLabel(view.gameObject), Is.EqualTo("Add 2 test rooms"));
            Tap(view.gameObject, "Playtest rooms toggle");
            Assert.That(PlayerPrefs.HasKey(saveKey + ".entitlements"), Is.True, "the playtest grant is cached");
            Assert.That(ToggleLabel(view.gameObject), Is.EqualTo("Remove test rooms"));
            Tap(view.gameObject, "Close more rooms");
            Assert.That(Child<RectTransform>(view.gameObject, "Home full").gameObject.activeInHierarchy, Is.False);

            Tap(view.gameObject, "+ Adopt");
            Adopt(view.gameObject, "Ivy");
            Assert.That(PlayerPrefs.HasKey(saveKey + ".slot3"), Is.True, "a third baby takes slot 3");

            // Restore Purchases lives in the household settings, behind the gate.
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Household settings");
            Assert.That(Child<RectTransform>(view.gameObject, "Household Settings Panel").gameObject.activeInHierarchy, Is.False);
            PassGate(view.gameObject);
            Tap(view.gameObject, "Restore purchases");
            Assert.That(Child<Text>(view.gameObject, "Settings Feedback").text, Is.EqualTo("Your purchases are up to date."));

            // Revoking the test rooms works like a refund: Ivy rests, read-only, and her save is untouched. Home offers more
            // rooms only while it is full, so this goes through the grown-ups' shop.
            Tap(view.gameObject, "Settings more rooms");
            Tap(view.gameObject, "Rooms Shelf Tab");
            Tap(view.gameObject, "Offer home.rooms2");
            var ivySave = PlayerPrefs.GetString(saveKey + ".slot3");
            Tap(view.gameObject, "Get it");
            Assert.That(Child<Text>(view.gameObject, "Offer Feedback").text, Does.Contain("resting"));
            Tap(view.gameObject, "Back to shelf");
            Tap(view.gameObject, "Close premium");
            Tap(view.gameObject, "Close settings");
            Assert.That(Child<RectTransform>(view.gameObject, "Home card Ivy Resting").gameObject.activeInHierarchy, Is.True);
            Assert.That(HasObject(view.gameObject, "Home card Leo Resting"), Is.False);
            Assert.That(HasButton(view.gameObject, "Say goodbye to Ivy"), Is.False, "a resting companion is read-only");
            Assert.That(HasButton(view.gameObject, "+ Adopt"), Is.False);
            Assert.That(Child<RectTransform>(view.gameObject, "Home full").gameObject.activeInHierarchy, Is.True);

            // Saying goodbye to an awake baby while another rests hands the room over, and the copy says so.
            Goodbye(view.gameObject, "Leo");
            Tap(view.gameObject, "Continue goodbye");
            Assert.That(Child<Text>(view.gameObject, "Goodbye Detail").text, Does.Contain("Leo's room will go to Ivy, who wakes up"));
            Tap(view.gameObject, "Keep companion");
            Assert.That(Child<RectTransform>(view.gameObject, "Home card Ivy Resting").gameObject.activeInHierarchy, Is.True,
                "keeping Leo leaves Ivy resting");
            Tap(view.gameObject, "Wake Ivy");
            Assert.That(Child<RectTransform>(view.gameObject, "Wake Panel").gameObject.activeInHierarchy, Is.True,
                "a tap on a resting companion asks who should rest instead");
            Tap(view.gameObject, "Keep resting");
            Tap(view.gameObject, "Home card Mia");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Mia"), "a resting companion is never active");
            Assert.That(PlayerPrefs.GetString(saveKey + ".slot3"), Is.EqualTo(ivySave), "a resting companion makes no writes");
            UnityEngine.Object.Destroy(view.gameObject);
            yield return null;

            var restored = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Mia"), "Ivy still rests after a restart");
            Assert.That(PlayerPrefs.GetString(saveKey + ".slot3"), Is.EqualTo(ivySave), "a restart makes no resting writes");
            Tap(restored.gameObject, "Home");
            Assert.That(Child<RectTransform>(restored.gameObject, "Home card Ivy Resting").gameObject.activeInHierarchy, Is.True);

            // The player chooses who stays awake.
            Tap(restored.gameObject, "Wake Ivy");
            Assert.That(Child<RectTransform>(restored.gameObject, "Wake Panel").gameObject.activeInHierarchy, Is.True);
            Tap(restored.gameObject, "Rest Leo instead");
            Assert.That(Child<RectTransform>(restored.gameObject, "Home card Leo Resting").gameObject.activeInHierarchy, Is.True);
            Assert.That(HasObject(restored.gameObject, "Home card Ivy Resting"), Is.False);

            // Restoring the rooms wakes everyone.
            Tap(restored.gameObject, "More rooms");
            PassGate(restored.gameObject);
            Tap(restored.gameObject, "Playtest rooms toggle");
            Tap(restored.gameObject, "Close more rooms");
            Assert.That(HasObject(restored.gameObject, "Home card Leo Resting"), Is.False);
            Assert.That(HasObject(restored.gameObject, "Home card Ivy Resting"), Is.False);
            Tap(restored.gameObject, "Home card Leo");
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Leo"));
            Tap(restored.gameObject, "Home");
            Tap(restored.gameObject, "Home card Ivy");
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Ivy"));

            // Next day is a playtest tool: players don't see it, and Developer mode (behind the gate) brings it out.
            Assert.That(Child<Button>(restored.gameObject, "Preview next day").gameObject.activeSelf, Is.False);
            Tap(restored.gameObject, "Home");
            Tap(restored.gameObject, "Household settings");
            PassGate(restored.gameObject);
            Tap(restored.gameObject, "Developer mode");
            Tap(restored.gameObject, "Close settings");
            Tap(restored.gameObject, "Home card Ivy");
            Assert.That(Child<Button>(restored.gameObject, "Preview next day").gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator HouseholdAdoptsACatBesideABabyAndRestoresIt()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var view = NurseryStartup.StartPreview(saveKey);
            yield return null;

            // Who's joining your home? A pet: the cat, the hamster, the dog, the fish and the rabbit have all arrived.
            Tap(view.gameObject, "Adopt a pet");
            Assert.That(Child<RectTransform>(view.gameObject, "Pet Adoption Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Button>(view.gameObject, "Species Rabbit").interactable, Is.True, "the rabbit has arrived");
            Assert.That(Child<Text>(view.gameObject, "Species Rabbit Note").text, Is.EqualTo("Loves to hop"));
            Assert.That(Child<Text>(view.gameObject, "Species Dog Note").text, Is.EqualTo("Loves a walk"));
            Assert.That(Child<Text>(view.gameObject, "Species Fish Note").text, Is.EqualTo("One visit a day"));
            Tap(view.gameObject, "Species Cat");
            // A home's first cat or dog starts with the welcome wish; a free pet from the rescue is one tap away.
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");

            // Locked breeds can be previewed but not chosen; the free starter can.
            Tap(view.gameObject, "Breed Tabby");
            Assert.That(Child<Button>(view.gameObject, "Breed next").interactable, Is.False, "an earned breed waits for its goal");
            Assert.That(Child<Text>(view.gameObject, "Pet breed detail").text, Does.Contain("full care day"));
            Tap(view.gameObject, "Breed Bengal");
            Assert.That(Child<Text>(view.gameObject, "Breed Bengal Status").text, Is.EqualTo("Wish"));
            Assert.That(Child<Button>(view.gameObject, "Breed next").gameObject.activeInHierarchy, Is.False);
            Assert.That(Child<Button>(view.gameObject, "Breed wish").gameObject.activeInHierarchy, Is.True, "Pet Wish can find it");
            Tap(view.gameObject, "Breed Domestic shorthair");
            Tap(view.gameObject, "Coat Gray");
            var preview = Child<SpriteRenderer>(view.gameObject, "Pet awake artwork");
            Assert.That(preview.gameObject.activeInHierarchy && preview.enabled && preview.sprite != null, Is.True,
                "the breed picker previews the cat in the room");
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Newborn artwork").gameObject.activeInHierarchy, Is.False,
                "the baby steps aside for the pet preview");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Pip";
            Tap(view.gameObject, "Adopt pet");

            // The cat's room: slot 1 stays free for a baby.
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Pip"));
            Assert.That(Child<Text>(view.gameObject, "Age").text, Does.Contain("Kitten"));
            Assert.That(PlayerPrefs.HasKey(saveKey), Is.False, "a pet never takes slot 1");
            Assert.That(PlayerPrefs.GetString(saveKey + ".slot2"), Does.StartWith("<pet"));
            Assert.That(Child<RectTransform>(view.gameObject, "Pet Care Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<RectTransform>(view.gameObject, "Fullness").gameObject.activeInHierarchy, Is.False);
            Assert.That(NeedTile(view.gameObject, "Fullness"), Is.EqualTo("Pet care Feed"), "the room shows the cat's own needs");
            var fullness = NeedValue(view.gameObject, "Pet need Fullness");
            Tap(view.gameObject, "Pet care Feed");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("Pip"));
            yield return BarsSettle();
            Assert.That(NeedValue(view.gameObject, "Pet need Fullness"), Is.GreaterThan(fullness));
            Tap(view.gameObject, "Pet care Pet");
            Tap(view.gameObject, "Pet care Nap");
            Assert.That(Child<Button>(view.gameObject, "Home").gameObject.activeInHierarchy, Is.True);

            // Home shows the cat and how it feels; a baby joins beside it.
            Tap(view.gameObject, "Home");
            Assert.That(Child<Text>(view.gameObject, "Home mood").text, Is.Not.Empty);
            Assert.That(Child<Image>(view.gameObject, "Home card Pip Portrait Face").sprite, Is.Not.Null);
            Tap(view.gameObject, "+ Adopt");
            Adopt(view.gameObject, "Mia");
            Assert.That(PlayerPrefs.HasKey(saveKey), Is.True, "the baby takes slot 1");
            Assert.That(SwitchLabel(view.gameObject), Is.EqualTo("Switch to Pip"));
            Tap(view.gameObject, "Home");
            Assert.That(HasButton(view.gameObject, "+ Adopt"), Is.False, "a baby and a cat fill the two free rooms");
            UnityEngine.Object.Destroy(view.gameObject);
            yield return null;

            var restored = NurseryStartup.StartPreview(saveKey);
            yield return null;
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Mia"));
            Tap(restored.gameObject, "Switch companion");
            Assert.That(Child<Text>(restored.gameObject, "Baby Name").text, Is.EqualTo("Pip"), "the cat reopens in its room");
            Assert.That(Child<RectTransform>(restored.gameObject, "Pet Care Panel").gameObject.activeInHierarchy, Is.True);
            for (var day = 0; day < 7; day++)
                NextDay(restored.gameObject, "Pet preview next day");
            Assert.That(Child<Text>(restored.gameObject, "Age").text, Does.Contain("Grown cat"));
            Assert.That(Child<Text>(restored.gameObject, "Pet Reaction").text, Does.Contain("grown up"));

            Tap(restored.gameObject, "Home");
            Goodbye(restored.gameObject, "Pip");
            Tap(restored.gameObject, "Continue goodbye");
            Tap(restored.gameObject, "Confirm goodbye");
            Assert.That(PlayerPrefs.HasKey(saveKey + ".slot2"), Is.False);
            Assert.That(Child<Image>(restored.gameObject, "Keepsake Pip Portrait Face").sprite, Is.Not.Null, "a keepsake stays");
        }

        // Care slice 7 on a fake clock: the cat's routine strip, breakfast on time, Next day without care until the
        // cat is under the weather, sick fifteen minutes into the visit, the vet's visit, two medicine doses in two
        // meal windows, a milestone in the bubble and in the journal, and Growth's projection.
        [UnityTest]
        public IEnumerator CatKeepsItsRoutineSeesTheVetAndPounces()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Cat");
            // A home's first cat or dog starts with the welcome wish; a free pet from the rescue is one tap away.
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Domestic shorthair");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Pip";
            Tap(view.gameObject, "Adopt pet");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Pip"));
            Assert.That(HasObject(view.gameObject, "Routine Breakfast") && HasObject(view.gameObject, "Routine Play") &&
                HasObject(view.gameObject, "Routine Dinner") && HasObject(view.gameObject, "Routine Nap") &&
                HasObject(view.gameObject, "Routine Brush"), Is.True, "the strip shows the cat's windows");
            Assert.That(Child<Button>(view.gameObject, "Take a pet photo").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Button>(view.gameObject, "Pet growth").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Button>(view.gameObject, "Vet").gameObject.activeInHierarchy, Is.False, "a well cat needs no vet");

            // Two days later, breakfast is on time (the first day is excused).
            clock = new DateTimeOffset(2026, 3, 4, 8, 30, 0, TimeSpan.Zero);
            var bubbles = new List<string>();
            Tap(view.gameObject, "Pet care Feed");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            Assert.That(bubbles[0], Does.Contain("right on time"));

            // Next day without care: the cat's needs fall until it is under the weather.
            for (var day = 0; day < 8 && Child<Image>(view.gameObject, "Condition Chip").gameObject.activeInHierarchy == false; day++)
            {
                clock = clock.AddMinutes(1);
                NextDay(view.gameObject, "Pet preview next day");
                bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            }

            Assert.That(Child<Text>(view.gameObject, "Condition Chip Label").text, Is.EqualTo("Under the weather"));
            Assert.That(Child<Text>(view.gameObject, "Pet Health Caption").text, Is.EqualTo("Free visit"));
            Assert.That(bubbles.Any(text => text.Contains("pounced")), Is.True, "the first pounce is celebrated");

            // Fifteen minutes into the visit, Health below 30 makes the cat sick: it rests with a thermometer.
            clock = clock.AddMinutes(21);
            Tap(view.gameObject, "Pet care Pet");
            Assert.That(Child<Text>(view.gameObject, "Condition Chip Label").text, Is.EqualTo("Sick — needs the vet"));
            Tap(view.gameObject, "Pet care Wand");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("too poorly"));
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Pet health thermometer").enabled, Is.True);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Pet rest artwork").color.a, Is.GreaterThan(0.5f),
                "a sick cat rests");

            Tap(view.gameObject, "Vet");
            Assert.That(Child<RectTransform>(view.gameObject, "Doctor Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Doctor Heading").text, Does.Contain("the vet"));
            Tap(view.gameObject, "Visit vet");
            Assert.That(Child<Text>(view.gameObject, "Doctor Scene").text, Does.Contain("needs rest and medicine"));
            Assert.That(Child<Text>(view.gameObject, "Condition Chip Label").text, Is.EqualTo("Recovering · medicine 0 of 2"));
            Tap(view.gameObject, "Close doctor");
            Assert.That(Child<RectTransform>(view.gameObject, "Pet Care Panel").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Pet medicine");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("Dose 1 of 2"));
            Tap(view.gameObject, "Pet medicine");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("already had medicine with this meal"),
                "one dose per meal, and the tile says so");

            clock = new DateTimeOffset(2026, 3, 4, 18, 30, 0, TimeSpan.Zero);
            Tap(view.gameObject, "Pet care Feed");
            Tap(view.gameObject, "Pet medicine");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("Well again"));
            Assert.That(Child<Image>(view.gameObject, "Condition Chip").gameObject.activeInHierarchy, Is.False);

            // Growth projects the next milestone; the journal keeps the pounce.
            Tap(view.gameObject, "Pet growth");
            Assert.That(Child<RectTransform>(view.gameObject, "Development Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(GrowthStep(view.gameObject, 0, "Name"), Is.EqualTo("Pounce"));
            Assert.That(Child<Button>(view.gameObject, "Read a story").gameObject.activeInHierarchy, Is.False);
            Tap(view.gameObject, "Journal");
            Assert.That(Child<Text>(view.gameObject, "Journal Heading").text, Is.EqualTo("Pip's journal"));
            var titles = Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)).ToList();
            if (Child<Button>(view.gameObject, "Older journal page").interactable)
                Tap(view.gameObject, "Older journal page");
            titles.AddRange(Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)));
            Assert.That(titles.Any(title => title.Contains("First pounce")), Is.True, "the pounce is in the journal");
            Tap(view.gameObject, "Close journal");
            Tap(view.gameObject, "Done");
            Assert.That(Child<RectTransform>(view.gameObject, "Pet Care Panel").gameObject.activeInHierarchy, Is.True);
        }

        // A cat that was tapped too often answers with its whole body: a move hides the sitting cat while it plays and gives it
        // back, the next tap gets the next move, a stroke makes up with it at once, and a bite says when it lands.
        [UnityTest]
        public IEnumerator CatTappedTooOftenAnswersWithItsWholeBody()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Cat");
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Domestic shorthair");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Miso";
            Tap(view.gameObject, "Adopt pet");
            yield return null;

            var cat = view.GetComponentInChildren<PetVisuals>(true);
            var move = Child<SpriteRenderer>(view.gameObject, "Cat reaction");
            var sitting = Child<SpriteRenderer>(view.gameObject, "Pet awake artwork");
            Assert.That(cat.TrySwat(Vector2.zero, out _), Is.False, "a calm cat takes an ordinary tap");
            cat.Annoy(false);
            Assert.That(cat.TrySwat(Vector2.zero, out var bite) && cat.IsAnswering, Is.True, "the tap that was too much gets an answer");
            Assert.That(bite.HasValue, Is.False, "it swats before it bites");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(move.enabled && move.color.a > 0.99f, Is.True);
            Assert.That(sitting.color.a, Is.LessThan(0.01f), "the move hides the sitting cat");
            for (var frame = 0; frame < 2000 && cat.IsAnswering; frame++)
                yield return null;
            yield return null;
            Assert.That(move.enabled, Is.False);
            Assert.That(sitting.color.a, Is.GreaterThan(0.99f), "and gives it back");

            Assert.That(cat.Feeling, Is.EqualTo(PetFeeling.Angry), "it is still cross for a moment");
            Assert.That(cat.TrySwat(Vector2.zero, out bite) && cat.IsAnswering, Is.True, "a tap then gets the next move");
            yield return null;
            Tap(view.gameObject, "Pet care Pet");
            Assert.That(cat.IsAnswering, Is.False, "a stroke makes up with it");
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(cat.Feeling, Is.Not.EqualTo(PetFeeling.Angry));

            cat.Annoy(true);
            Assert.That(cat.TrySwat(Vector2.zero, out bite) && bite.HasValue && bite.Value > 0.5f, Is.True, "a bite takes a moment to land");
            // Tapped on and on, it goes straight from one move into the next.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(cat.TrySwat(Vector2.zero, out bite) && !bite.HasValue, Is.True, "busy pouncing, it minds no tap");
            for (var frame = 0; frame < 2000 && !cat.AnswersAgain; frame++)
                yield return null;
            Assert.That(cat.TrySwat(Vector2.zero, out bite) && bite.HasValue, Is.True, "a tap as it sits down lines up the next move");
            Assert.That(cat.AnswersAgain, Is.False, "one at a time");
            var lands = Time.unscaledTime + bite.Value;
            for (var frame = 0; frame < 2000 && Time.unscaledTime < lands; frame++)
            {
                Assert.That(cat.IsAnswering && move.color.a > 0.99f && sitting.color.a < 0.01f, Is.True, "without the sitting cat in between");
                yield return null;
            }
        }

        // The drawing of a cat sitting and facing you stays upright, on the floor and in one place, whatever is going on: with its
        // side view still loading it waits there, and once it is in, that is what walks, plays and welcomes you.
        [UnityTest]
        public IEnumerator CatSitsStillUnlessItIsDrawnMoving()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Cat");
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Domestic shorthair");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Miso";
            Tap(view.gameObject, "Adopt pet");
            yield return new WaitForSecondsRealtime(0.5f);

            var cat = view.GetComponentInChildren<PetVisuals>(true);
            var sitting = Child<SpriteRenderer>(view.gameObject, "Pet awake artwork");
            var happenings = new Action[]
            {
                () => cat.SetMood(1), () => cat.Boop(), () => cat.PlayReunion(3, .3f), () => cat.LookToward(Vector2.zero),
                () => Tap(view.gameObject, "Pet care Feed"), () => cat.WalkToward(Vector2.zero), () => cat.Feel(PetFeeling.Scared),
                () => cat.Boop(),
            };
            Vector3? before = null;
            foreach (var happening in happenings)
            {
                happening();
                for (var until = Time.unscaledTime + 1.2f; Time.unscaledTime < until;)
                {
                    yield return null;
                    // (its eyes and its breath move; so may the drawing, but only unseen, behind the side view)
                    var at = sitting.enabled && sitting.color.a > .99f ? sitting.transform.position : (Vector3?)null;
                    if (at.HasValue)
                    {
                        var side = sitting.transform.TransformPoint(Vector3.right) - at.Value;
                        Assert.That(Mathf.Abs(side.y), Is.LessThan(.0001f), "it never tilts");
                        if (before.HasValue)
                        {
                            Assert.That(Mathf.Abs(at.Value.x - before.Value.x), Is.LessThan(.04f), "it never slides along");
                            Assert.That(Mathf.Abs(at.Value.y - before.Value.y), Is.LessThan(.04f), "it never hops");
                        }
                    }

                    before = at;
                }
            }
        }

        // P2 on a fake clock: a hamster adopted through the species row and the breed picker (an earned and a premium breed
        // preview, the free Syrian golden adopted), its habitat, its routine strip (day nap, wheel, dinner, bedding), a
        // day nap that care wakes it from, dinner and wheel time on time in the evening, its first spin on the wheel in the
        // bubble and the journal, and its Home card.
        [UnityTest]
        public IEnumerator HamsterNapsByDayAndRunsItsWheelInTheEvening()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 10, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Assert.That(Child<Text>(view.gameObject, "Species Hamster Note").text, Is.EqualTo("Naps all day"));
            Tap(view.gameObject, "Species Hamster");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Winter white");
            Assert.That(Child<Button>(view.gameObject, "Breed next").interactable, Is.False, "an earned hamster waits for its goal");
            Assert.That(Child<Text>(view.gameObject, "Pet breed detail").text, Does.Contain("full care day for a hamster"));
            Tap(view.gameObject, "Breed Teddy bear");
            Assert.That(Child<Text>(view.gameObject, "Breed Teddy bear Status").text, Is.EqualTo("Premium"));
            Tap(view.gameObject, "Breed Syrian golden");
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Pet habitat back").enabled, Is.True, "the hamster lives in its habitat");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Nib";
            Tap(view.gameObject, "Adopt pet");

            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Nib"));
            Assert.That(Child<Text>(view.gameObject, "Age").text, Does.Contain("Hamster pup"));
            Assert.That(NeedTile(view.gameObject, "Bedding"), Is.EqualTo("Pet care FluffBedding"), "the room shows the hamster's own needs");
            Assert.That(HasObject(view.gameObject, "Routine Day nap") && HasObject(view.gameObject, "Routine Wheel") &&
                HasObject(view.gameObject, "Routine Dinner") && HasObject(view.gameObject, "Routine Bedding"), Is.True,
                "the strip shows the hamster's day");

            // Newly home, it is up and plays by day.
            Tap(view.gameObject, "Pet care Wheel");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("hops on the wheel"));

            // The next day it naps through the morning until hands-on care wakes it gently.
            clock = new DateTimeOffset(2026, 3, 3, 10, 0, 0, TimeSpan.Zero);
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Home card Nib");
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Pet rest artwork").color.a, Is.GreaterThan(0.5f),
                "a napping hamster curls up in its rest pose");
            Tap(view.gameObject, "Pet care GentleHold");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("wakes with a big yawn"));

            // Two days later, in the evening: dinner and wheel time on time.
            clock = new DateTimeOffset(2026, 3, 4, 17, 30, 0, TimeSpan.Zero);
            var bubbles = new List<string>();
            Tap(view.gameObject, "Pet care Bowl");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            Assert.That(bubbles[0], Does.Contain("Dinner time"));
            Tap(view.gameObject, "Pet care Wheel");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            Assert.That(bubbles[1], Does.Contain("Wheel time"));
            Tap(view.gameObject, "Pet care FluffBedding");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);

            for (var day = 0; day < 4 && !bubbles.Any(text => text.Contains("spin on the wheel")); day++)
            {
                clock = clock.AddMinutes(1);
                NextDay(view.gameObject, "Pet preview next day");
                bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            }

            Assert.That(bubbles.Any(text => text.Contains("spin on the wheel")), Is.True, "the first wheel spin is celebrated");
            Tap(view.gameObject, "Pet growth");
            Tap(view.gameObject, "Journal");
            var titles = Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)).ToList();
            if (Child<Button>(view.gameObject, "Older journal page").interactable)
                Tap(view.gameObject, "Older journal page");
            titles.AddRange(Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)));
            Assert.That(titles.Any(title => title.Contains("First spin on the wheel")), Is.True, "the wheel is in the journal");
            Tap(view.gameObject, "Close journal");
            Tap(view.gameObject, "Done");

            Tap(view.gameObject, "Home");
            Assert.That(Child<Image>(view.gameObject, "Home card Nib Portrait Face").sprite, Is.Not.Null);
            Assert.That(PlayerPrefs.GetString(saveKey + ".slot2"), Does.StartWith("<pet version=\"2\"><name>Nib</name><species>4</species>"));
        }

        // P3 on a fake clock: a dog adopted through the species row and the breed picker (an earned Golden, a Corgi only Pet
        // Wish can find, the free mixed breed adopted), its two-walk routine strip, the biggest welcome
        // after a long weekend away, a morning walk and breakfast on time, the evening walk, two training sessions that
        // teach Sit, its first fetch in the bubble and the journal, the trick in Growth and its Home card.
        [UnityTest]
        public IEnumerator DogWalksTwiceLearnsATrickAndGreetsItsFamily()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 7, 30, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Assert.That(Child<Button>(view.gameObject, "Species Dog").interactable, Is.True, "the dog has arrived");
            Tap(view.gameObject, "Species Dog");
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Golden");
            Assert.That(Child<Button>(view.gameObject, "Breed next").interactable, Is.False, "an earned dog waits for its goal");
            Assert.That(Child<Text>(view.gameObject, "Pet breed detail").text, Does.Contain("a walk or fetch"));
            Tap(view.gameObject, "Breed Corgi");
            Assert.That(Child<Text>(view.gameObject, "Breed Corgi Status").text, Is.EqualTo("Wish"));
            Assert.That(Child<Button>(view.gameObject, "Breed wish").gameObject.activeInHierarchy, Is.True, "Pet Wish can find it");
            var corgi = Child<SpriteRenderer>(view.gameObject, "Pet awake artwork");
            Assert.That(corgi.enabled && corgi.sprite != null, Is.True, "the Corgi can be previewed");
            Tap(view.gameObject, "Breed Mixed breed");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Biscuit";
            Tap(view.gameObject, "Adopt pet");

            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Biscuit"));
            Assert.That(Child<Text>(view.gameObject, "Age").text, Does.Contain("Puppy"));
            Assert.That(NeedTile(view.gameObject, "Exercise"), Is.EqualTo("Pet care Walk"), "the room shows the dog's own needs");
            Assert.That(HasObject(view.gameObject, "Routine Walk") && HasObject(view.gameObject, "Routine Breakfast") &&
                HasObject(view.gameObject, "Routine Dinner") && HasObject(view.gameObject, "Routine Bed") &&
                HasObject(view.gameObject, "Routine Brush"), Is.True, "the strip shows the dog's day with its walks");

            // A long weekend later: the biggest welcome, then a morning walk and breakfast on time.
            clock = new DateTimeOffset(2026, 3, 5, 7, 10, 0, TimeSpan.Zero);
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Home card Biscuit");
            var bubbles = new List<string> { Child<Text>(view.gameObject, "Pet Reaction").text };
            Assert.That(bubbles[0], Does.Contain("biggest welcome"), "the welcome grows with the time away");
            Tap(view.gameObject, "Pet care Walk");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            Assert.That(bubbles[1], Does.Contain("morning walk"));
            Tap(view.gameObject, "Pet care Feed");
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("right on time"));

            // After school: the evening walk, games of fetch, and two training sessions that teach a trick.
            clock = new DateTimeOffset(2026, 3, 5, 16, 0, 0, TimeSpan.Zero);
            Tap(view.gameObject, "Pet care Walk");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            Assert.That(bubbles.Last(), Does.Contain("Walkies"));
            Tap(view.gameObject, "Pet care Fetch");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            Tap(view.gameObject, "Pet care Fetch");
            bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            Assert.That(bubbles.Last(), Does.Contain("Teach a trick in the Grow tab"), "two games of fetch point to the tricks");
            Tap(view.gameObject, "Pet tricks");
            yield return Train(view.gameObject, "Sit");
            Assert.That(Child<Text>(view.gameObject, "Tricks Status").text, Does.Contain("Sit 3/5"));
            yield return Train(view.gameObject, "Sit");
            Assert.That(Child<Text>(view.gameObject, "Tricks Status").text, Does.Contain("learned Sit"));
            Tap(view.gameObject, "Close tricks");

            for (var day = 0; day < 5 && !bubbles.Any(text => text.Contains("Fetch!")); day++)
            {
                clock = clock.AddMinutes(1);
                NextDay(view.gameObject, "Pet preview next day");
                bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            }

            Assert.That(string.Join(" | ", bubbles), Does.Contain("Fetch!"), "the first fetch is celebrated");
            Tap(view.gameObject, "Pet growth");
            Tap(view.gameObject, "Journal");
            var titles = Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)).ToList();
            if (Child<Button>(view.gameObject, "Older journal page").interactable)
                Tap(view.gameObject, "Older journal page");
            titles.AddRange(Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)));
            Assert.That(titles.Any(title => title.Contains("First fetch")), Is.True, "the first fetch is in the journal");
            Tap(view.gameObject, "Close journal");
            Tap(view.gameObject, "Done");

            Tap(view.gameObject, "Home");
            Assert.That(Child<Image>(view.gameObject, "Home card Biscuit Portrait Face").sprite, Is.Not.Null);
            Assert.That(PlayerPrefs.GetString(saveKey + ".slot2"), Does.StartWith("<pet version=\"2\"><name>Biscuit</name><species>1</species>"));
        }

        // P4 on a fake clock: a fish adopted through the species row and the breed picker (an earned Guppy, the premium Neon
        // tetra school previewed, the free Goldfish adopted), its tank, its one-visit routine strip, swimming to the glass to
        // say hello the next morning, a morning hello and the day's sprinkle on time, extra flakes ignored, glass time, a
        // quick wipe of the glass, a water change and lights off, its first dart to the glass in the bubble and the journal,
        // and its Home card.
        [UnityTest]
        public IEnumerator FishSwimsToTheGlassAndKeepsItsWaterFresh()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            // Adopted before dawn, so the first day's grace (24 hours) has ended when the next morning's windows open.
            var clock = new DateTimeOffset(2026, 3, 2, 6, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Assert.That(Child<Button>(view.gameObject, "Species Fish").interactable, Is.True, "the fish has arrived");
            Tap(view.gameObject, "Species Fish");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Guppy");
            Assert.That(Child<Button>(view.gameObject, "Breed next").interactable, Is.False, "an earned fish waits for its goal");
            Assert.That(Child<Text>(view.gameObject, "Pet breed detail").text, Does.Contain("glass time"));
            Tap(view.gameObject, "Breed Neon tetra school");
            Assert.That(Child<Text>(view.gameObject, "Breed Neon tetra school Status").text, Is.EqualTo("Premium"),
                "the Neon tetra school is premium");
            Assert.That(Child<Button>(view.gameObject, "Breed next").interactable, Is.False, "a premium breed is not owned on the Web");
            var school = Child<SpriteRenderer>(view.gameObject, "Pet awake artwork");
            Assert.That(school.enabled && school.sprite != null, Is.True, "the school can be previewed");
            Tap(view.gameObject, "Breed Goldfish");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Bubbles";
            Tap(view.gameObject, "Adopt pet");

            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Bubbles"));
            Assert.That(Child<Text>(view.gameObject, "Age").text, Does.Contain("Little fish"));
            Assert.That(NeedTile(view.gameObject, "Calm"), Is.EqualTo("Pet care FollowFinger"), "the room shows the fish's own needs");
            Assert.That(NeedTile(view.gameObject, "Water"), Is.EqualTo("Pet care WaterChange"));
            var tank = Child<SpriteRenderer>(view.gameObject, "Pet habitat back");
            Assert.That(tank.enabled && tank.sprite != null, Is.True, "the fish swims in its tank");
            Assert.That(HasObject(view.gameObject, "Routine Hello") && HasObject(view.gameObject, "Routine Food") &&
                HasObject(view.gameObject, "Routine Glass time") && HasObject(view.gameObject, "Routine Lights off") &&
                HasObject(view.gameObject, "Routine Wipe"), Is.True, "the strip shows the fish's one-visit day");
            Assert.That(Child<Button>(view.gameObject, "Pet care Rest").GetComponentInChildren<Text>().text, Is.EqualTo("Lights off"),
                "a fish's bedtime is lights off");

            // The next morning: the fish swims to the glass to say hello, then the morning hello at the glass and the day's
            // sprinkle on time; extra flakes are ignored.
            clock = new DateTimeOffset(2026, 3, 3, 7, 10, 0, TimeSpan.Zero);
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Home card Bubbles");
            var bubbles = new List<string> { Child<Text>(view.gameObject, "Pet Reaction").text };
            Assert.That(bubbles[0], Does.Contain("swims straight to the glass"), "its signature hello");
            bubbles.Add(Said(view.gameObject, "Pet care FollowFinger"));
            Assert.That(bubbles.Last(), Does.Contain("Good morning"));
            bubbles.Add(Said(view.gameObject, "Pet care SprinkleFood"));
            Assert.That(bubbles.Last(), Does.Contain("A sprinkle of flakes"));
            bubbles.Add(Said(view.gameObject, "Pet care SprinkleFood"));
            Assert.That(bubbles.Last(), Does.Contain("ignores the extra flakes"));

            // After school: glass time, a wipe and a water change; at bedtime, lights off.
            clock = new DateTimeOffset(2026, 3, 3, 16, 0, 0, TimeSpan.Zero);
            bubbles.Add(Said(view.gameObject, "Pet care FollowFinger"));
            Assert.That(bubbles.Last(), Does.Contain("Glass time!"));
            // Wiping the glass is a little wipe gesture with a one-tap Quick wipe, like the diaper cleanup.
            Tap(view.gameObject, "Pet care WipeGlass");
            Assert.That(Child<RectTransform>(view.gameObject, "Glass wipe mat").gameObject.activeInHierarchy, Is.True,
                "the wipe sheet opens");
            Assert.That(Child<Button>(view.gameObject, "Finish glass").interactable, Is.False, "Done waits for the smudges");
            bubbles.Add(Said(view.gameObject, "Quick wipe glass"));
            Assert.That(bubbles.Last(), Does.Contain("sparkly clean"));
            Assert.That(Child<RectTransform>(view.gameObject, "Glass wipe mat").gameObject.activeInHierarchy, Is.False,
                "and closes once the glass is clean");
            bubbles.Add(Said(view.gameObject, "Pet care WaterChange"));
            Assert.That(bubbles.Last(), Does.Contain("Fresh, clear water"));
            clock = new DateTimeOffset(2026, 3, 3, 20, 0, 0, TimeSpan.Zero);
            bubbles.Add(Said(view.gameObject, "Pet care Rest"));
            Assert.That(bubbles.Last(), Does.Contain("Lights off"));

            for (var day = 0; day < 5 && !bubbles.Any(text => text.Contains("darted right up to the glass")); day++)
            {
                clock = clock.AddMinutes(1);
                NextDay(view.gameObject, "Pet preview next day");
                bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            }

            Assert.That(bubbles.Any(text => text.Contains("darted right up to the glass")), Is.True, "the first dart is celebrated");
            Tap(view.gameObject, "Pet growth");
            Tap(view.gameObject, "Journal");
            var titles = Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)).ToList();
            if (Child<Button>(view.gameObject, "Older journal page").interactable)
                Tap(view.gameObject, "Older journal page");
            titles.AddRange(Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)));
            Assert.That(titles.Any(title => title.Contains("Darted to the glass")), Is.True, "the first dart is in the journal");
            Tap(view.gameObject, "Close journal");
            Tap(view.gameObject, "Done");

            Tap(view.gameObject, "Home");
            Assert.That(Child<Image>(view.gameObject, "Home card Bubbles Portrait Face").sprite, Is.Not.Null);
            Assert.That(PlayerPrefs.GetString(saveKey + ".slot2"), Does.StartWith("<pet version=\"2\"><name>Bubbles</name><species>2</species>"));
        }

        // P5 on a fake clock: a rabbit adopted through the species row and the breed picker (an earned Netherland dwarf, the
        // premium Lionhead previewed, the free Dutch adopted), its pen and its rings, its day on the strip (a dawn hop,
        // breakfast, the midday doze, floor time, dinner and the litter), floor time at dawn, greens and hay, a
        // rabbit woken from its doze at noon, a groom and the litter after school, its first binky in the bubble and the journal,
        // binkies at floor time once it is happy, and its Home card.
        [UnityTest]
        public IEnumerator RabbitBinkiesAtFloorTime()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            // Adopted early, so its first day's grace has ended when the next morning's windows open.
            var clock = new DateTimeOffset(2026, 3, 2, 6, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Assert.That(Child<Button>(view.gameObject, "Species Rabbit").interactable, Is.True, "the rabbit has arrived");
            Tap(view.gameObject, "Species Rabbit");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Netherland dwarf");
            Assert.That(Child<Button>(view.gameObject, "Breed next").interactable, Is.False, "an earned rabbit waits for its goal");
            Assert.That(Child<Text>(view.gameObject, "Pet breed detail").text, Does.Contain("floor time"));
            Tap(view.gameObject, "Breed Lionhead");
            Assert.That(Child<Text>(view.gameObject, "Breed Lionhead Status").text, Is.EqualTo("Premium"), "the Lionhead is premium");
            Assert.That(Child<Button>(view.gameObject, "Breed next").interactable, Is.False, "a premium breed is not owned on the Web");
            var lionhead = Child<SpriteRenderer>(view.gameObject, "Pet awake artwork");
            Assert.That(lionhead.enabled && lionhead.sprite != null, Is.True, "the Lionhead can be previewed");
            Tap(view.gameObject, "Breed Dutch");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Clover";
            Tap(view.gameObject, "Adopt pet");

            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Clover"));
            Assert.That(Child<Text>(view.gameObject, "Age").text, Does.Contain("Bunny"));
            Assert.That(NeedTile(view.gameObject, "Hay"), Is.EqualTo("Pet care Hay"), "the room shows the rabbit's own needs");
            Assert.That(NeedTile(view.gameObject, "Litter"), Is.EqualTo("Pet care Litter"));
            var pen = Child<SpriteRenderer>(view.gameObject, "Pet habitat back");
            Assert.That(pen.enabled && pen.sprite != null, Is.True, "the rabbit sits in its pen");
            Assert.That(HasObject(view.gameObject, "Routine Dawn hop") && HasObject(view.gameObject, "Routine Breakfast") &&
                HasObject(view.gameObject, "Routine Doze") && HasObject(view.gameObject, "Routine Floor time") &&
                HasObject(view.gameObject, "Routine Dinner") && HasObject(view.gameObject, "Routine Litter"), Is.True,
                "the strip shows the rabbit's day");
            Assert.That(Child<Button>(view.gameObject, "Pet care FloorTime").GetComponentInChildren<Text>().text,
                Is.EqualTo("Floor time"));

            // The next morning: floor time at dawn, then breakfast greens and a fresh hay rack.
            clock = new DateTimeOffset(2026, 3, 3, 7, 15, 0, TimeSpan.Zero);
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Home card Clover");
            var bubbles = new List<string> { Said(view.gameObject, "Pet care FloorTime") };
            Assert.That(bubbles.Last(), Does.Contain("Floor time at dawn"));
            bubbles.Add(Said(view.gameObject, "Pet care Greens"));
            Assert.That(bubbles.Last(), Does.Contain("Fresh greens"));
            bubbles.Add(Said(view.gameObject, "Pet care Hay"));
            Assert.That(bubbles.Last(), Does.Contain("hay rack"));

            // At noon it dozes, and wakes gently for its player.
            clock = new DateTimeOffset(2026, 3, 3, 12, 0, 0, TimeSpan.Zero);
            bubbles.Add(Said(view.gameObject, "Pet care FloorTime"));
            Assert.That(bubbles.Last(), Does.Contain("wakes from a doze"));

            // After school: a groom and the litter tidy; dinner later.
            clock = new DateTimeOffset(2026, 3, 3, 16, 0, 0, TimeSpan.Zero);
            bubbles.Add(Said(view.gameObject, "Pet care Groom"));
            Assert.That(bubbles.Last(), Does.Contain("gentle groom"));
            bubbles.Add(Said(view.gameObject, "Pet care Litter"));
            Assert.That(bubbles.Last(), Does.Contain("fresh tray"));
            clock = new DateTimeOffset(2026, 3, 3, 18, 0, 0, TimeSpan.Zero);
            bubbles.Add(Said(view.gameObject, "Pet care Greens"));

            for (var day = 0; day < 5 && !bubbles.Any(text => text.Contains("first binky")); day++)
            {
                clock = clock.AddMinutes(1);
                // Care before each preview day keeps the rabbit happy and well fed.
                foreach (var verb in new[] { "Hay", "Greens", "Groom", "Litter" })
                    Tap(view.gameObject, "Pet care " + verb);
                NextDay(view.gameObject, "Pet preview next day");
                bubbles.Add(Child<Text>(view.gameObject, "Pet Reaction").text);
            }

            Assert.That(bubbles.Any(text => text.Contains("first binky")), Is.True, "the first binky is celebrated");

            // A happy, well-cared rabbit binkies at floor time.
            clock = clock.AddMinutes(1);
            Tap(view.gameObject, "Pet care Hay");
            Tap(view.gameObject, "Pet care Greens");
            Tap(view.gameObject, "Pet care Litter");
            Tap(view.gameObject, "Pet care Groom");
            var floorTime = Said(view.gameObject, "Pet care FloorTime");
            Assert.That(floorTime.ToLowerInvariant().Contains("bink"), Is.True, "floor time ends in binkies: " + floorTime);

            Tap(view.gameObject, "Pet growth");
            Tap(view.gameObject, "Journal");
            var titles = Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)).ToList();
            if (Child<Button>(view.gameObject, "Older journal page").interactable)
                Tap(view.gameObject, "Older journal page");
            titles.AddRange(Enumerable.Range(1, 4).Select(row => JournalRow(view.gameObject, row)));
            Assert.That(titles.Any(title => title.Contains("First binky")), Is.True, "the first binky is in the journal");
            Tap(view.gameObject, "Close journal");
            Tap(view.gameObject, "Done");

            Tap(view.gameObject, "Home");
            Assert.That(Child<Image>(view.gameObject, "Home card Clover Portrait Face").sprite, Is.Not.Null);
            Assert.That(PlayerPrefs.GetString(saveKey + ".slot2"), Does.StartWith("<pet version=\"2\"><name>Clover</name><species>3</species>"));
        }

        // One training session on a trick: three treats, each given while the marker is in the green.
        private static IEnumerator Train(GameObject view, string trick)
        {
            Tap(view, "Trick " + trick);
            Tap(view, "Trick train");
            var marker = Child<RectTransform>(view, "Trick Marker");
            var green = Child<RectTransform>(view, "Trick Zone");
            for (var tries = 0; tries < 3; tries++)
            {
                var giveUp = Time.realtimeSinceStartup + 20;
                while ((marker.anchorMin.x < green.anchorMin.x || marker.anchorMin.x > green.anchorMax.x) && Time.realtimeSinceStartup < giveUp)
                    yield return null;
                Tap(view, "Trick now");
            }

            yield return new WaitForSecondsRealtime(3);
        }

        // Taps a care tile and returns what the pet's bubble says after it.
        private static string Said(GameObject root, string button)
        {
            Tap(root, button);
            return Child<Text>(root, "Pet Reaction").text;
        }

        // Helpers (monetization M4) on a fake clock: Grown-ups, behind the gate, adds the test helpers; the Routine sheet
        // tells what they do; the needs' bars show floor markers; Next day brings the return summary (helpers first,
        // the attention line last); the journal keeps a muted Sitter day; switching the feeder off removes its marker.
        // Then a cat's auto-feeder shows its stock in the room.
        [UnityTest]
        public IEnumerator HelpersHoldNeedsSteadyAndOnlyThePlayerRaises()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Adopt(view.gameObject, "Mia");
            Assert.That(ActiveFloors(view.gameObject), Is.EqualTo(0), "no helper, no floor marker");
            var opener = Child<RectTransform>(view.gameObject, "Routine Strip").gameObject.activeInHierarchy
                ? "Routine Strip" : "Open routine";
            Tap(view.gameObject, opener);
            Assert.That(Child<RectTransform>(view.gameObject, "Routine Helpers").gameObject.activeInHierarchy, Is.False,
                "the Routine sheet says nothing about helpers the household does not have");
            Tap(view.gameObject, "Close routine");

            // Grown-ups: the Helpers panel, behind the parental gate, with the test set (no shop in this build).
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Household settings");
            PassGate(view.gameObject);
            Tap(view.gameObject, "Settings helpers");
            Assert.That(Child<RectTransform>(view.gameObject, "Helpers Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Helpers Detail").text,
                Does.Contain("Helpers keep things steady while you're busy. Only you can help Mia grow."));
            Assert.That(Child<Button>(view.gameObject, "Helper Feeder").interactable, Is.False, "not owned yet");
            Tap(view.gameObject, "Playtest helpers toggle");
            Assert.That(Child<Text>(view.gameObject, "Helper Feeder Switch Label").text, Is.EqualTo("On"), "an owned helper is on by default");
            Tap(view.gameObject, "Close helpers");
            Assert.That(Child<RectTransform>(view.gameObject, "Household Settings Panel").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Close settings");
            Tap(view.gameObject, "Home card Mia");

            // The Routine sheet says what the plan looks after and what it leaves to the player.
            Tap(view.gameObject, opener);
            Assert.That(Child<RectTransform>(view.gameObject, "Routine Helpers").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Routine Helpers Do").text, Does.Contain("The Sitter"));
            Assert.That(Child<Text>(view.gameObject, "Routine Helpers Rest").text, Is.EqualTo("Only you can help Mia grow."));
            Tap(view.gameObject, "Close routine");
            Assert.That(ActiveFloors(view.gameObject), Is.EqualTo(3), "Fullness, Comfort and Clean show their helper floors");

            // Next day: the Sitter popped in. Helper events come first, the attention line last, and no shop link.
            NextDay(view.gameObject);
            var summary = Reaction(view.gameObject);
            Assert.That(summary, Does.StartWith("While you were busy, the Sitter"));
            Assert.That(summary, Does.EndWith("Mia missed you; a cuddle or story will help."));
            Assert.That(summary.ToLowerInvariant(), Does.Not.Contain("shop").And.Not.Contain("buy"));
            Tap(view.gameObject, "Development");
            Tap(view.gameObject, "Journal");
            Assert.That(JournalRow(view.gameObject, 1), Does.Contain("The Sitter popped in"), "a muted Sitter day");
            Tap(view.gameObject, "Close journal");
            Tap(view.gameObject, "Done");

            // Switching the feeder off (Grown-ups) removes its floor marker.
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Household settings");
            PassGate(view.gameObject);
            Tap(view.gameObject, "Settings helpers");
            Tap(view.gameObject, "Helper Feeder");
            Assert.That(Child<Text>(view.gameObject, "Helpers Feedback").text, Does.Contain("is off"));
            Tap(view.gameObject, "Close helpers");
            Tap(view.gameObject, "Close settings");
            Tap(view.gameObject, "Home card Mia");
            Tap(view.gameObject, "Soothe");
            Assert.That(ActiveFloors(view.gameObject), Is.EqualTo(2), "a switched-off helper shows no marker");

            // A cat's auto-feeder shows its stock in the room.
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "+ Adopt");
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Cat");
            // A home's first cat or dog starts with the welcome wish; a free pet from the rescue is one tap away.
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Domestic shorthair");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Pip";
            Tap(view.gameObject, "Adopt pet");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Pip"));
            Assert.That(HasObject(view.gameObject, "Feeder Stock") &&
                Child<RectTransform>(view.gameObject, "Feeder Stock").gameObject.activeInHierarchy, Is.False,
                "the feeder is switched off, so the room shows no feeder");
            Assert.That(ActiveFloors(view.gameObject), Is.EqualTo(2), "the ball launcher and litter box show their floors");
        }

        // Look packs: a locked special outfit carries "Special" and only previews with a calm line (no shop, no price);
        // Grown-ups → Looks & rooms adds a test pack, the outfit is saved, and removing the pack keeps the saved choice
        // while the chip comes back. A locked room theme previews in Decor and keeps the saved theme selected.
        [UnityTest]
        public IEnumerator LookPacksPreviewWhenLockedAndKeepTheChoiceAfterARefund()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Adopt(view.gameObject, "Mia");

            Tap(view.gameObject, "Style");
            Tap(view.gameObject, "Style tab More");
            Assert.That(Child<Text>(view.gameObject, "More Moss Badge Label").text, Is.EqualTo("Special"));
            Assert.That(Child<Text>(view.gameObject, "More Moss Badge Label").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "More Moss");
            var line = Child<Text>(view.gameObject, "Style Feedback").text;
            Assert.That(line, Is.EqualTo("Part of the Cozy knits pack — a grown-up can get it in Grown-ups."));
            Assert.That(line.ToLowerInvariant(), Does.Not.Contain("buy").And.Not.Contain("shop").And.Not.Contain("$"));
            Assert.That(Child<Image>(view.gameObject, "More Moss Selection").gameObject.activeSelf, Is.False, "a preview is not saved");
            Tap(view.gameObject, "Close style");

            // Grown-ups → Looks & rooms, behind the parental gate: the test build adds a pack (nothing is bought).
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Household settings");
            PassGate(view.gameObject);
            Tap(view.gameObject, "Settings looks");
            Assert.That(Child<RectTransform>(view.gameObject, "Looks Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Looks Pack Title 0").text, Is.EqualTo("Cozy knits"));
            Tap(view.gameObject, "Looks pack toggle 0");
            Assert.That(Child<Text>(view.gameObject, "Looks Feedback").text, Does.StartWith("Cozy knits added"));
            Tap(view.gameObject, "Close looks");
            Tap(view.gameObject, "Close settings");
            Tap(view.gameObject, "Home card Mia");

            Tap(view.gameObject, "Style");
            Tap(view.gameObject, "Style tab More");
            Assert.That(Child<Text>(view.gameObject, "More Moss Badge Label").gameObject.activeInHierarchy, Is.False, "owned: no chip");
            Tap(view.gameObject, "More Moss");
            Assert.That(Child<Image>(view.gameObject, "More Moss Selection").gameObject.activeSelf, Is.True);
            Tap(view.gameObject, "Close style");

            // Removing the pack (a refund) keeps the saved choice; the chip comes back and the baby shows Sage.
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Household settings");
            PassGate(view.gameObject);
            Tap(view.gameObject, "Settings looks");
            Tap(view.gameObject, "Looks pack toggle 0");
            Assert.That(Child<Text>(view.gameObject, "Looks Feedback").text, Does.Contain("stays saved"));
            Tap(view.gameObject, "Close looks");
            Tap(view.gameObject, "Close settings");
            Tap(view.gameObject, "Home card Mia");
            Tap(view.gameObject, "Style");
            Tap(view.gameObject, "Style tab More");
            Assert.That(Child<Image>(view.gameObject, "More Moss Selection").gameObject.activeSelf, Is.True, "the choice is kept");
            Assert.That(Child<Text>(view.gameObject, "More Moss Badge Label").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Close style");

            // A locked room theme previews and keeps the saved theme selected.
            Tap(view.gameObject, "Decor");
            Assert.That(Child<RectTransform>(view.gameObject, "Starlight Special").gameObject.activeInHierarchy, Is.True);
            Tap(view.gameObject, "Starlight");
            Assert.That(Child<Text>(view.gameObject, "Decor Feedback").text, Does.StartWith("Part of the Starlight pack"));
            Assert.That(Child<Text>(view.gameObject, "Sage Selection").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Starlight Selection").gameObject.activeInHierarchy, Is.False);
            Tap(view.gameObject, "Close decor");
        }

        // Talk time: Next day previews until First words (by day 23 whatever happens), the Talk tile and its feeling chips,
        // typing off by default and turned on in Grown-ups behind the gate, the calm safety message in the sheet with an
        // empty bubble, the journal's lines, and nothing typed in any saved key.
        [UnityTest]
        public IEnumerator RescuePetChoosesYouAndComesHomeWithItsName()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Dog");
            Tap(view.gameObject, "Wish free pet");
            Assert.That(Child<Text>(view.gameObject, "Rescue Heading").text, Is.EqualTo("Little Paws Rescue"));
            Assert.That(Child<Button>(view.gameObject, "Rescue pet 2").gameObject.activeInHierarchy, Is.True, "three pets to meet");
            var name = Child<Button>(view.gameObject, "Rescue pet 0").GetComponentInChildren<Text>().text;
            Tap(view.gameObject, "Rescue pet 0");
            Assert.That(Child<Text>(view.gameObject, "Rescue Heading").text, Is.EqualTo("Meet " + name));

            // Nobody can fail: try every hello until the pet chooses you (a slip only backs it off with a tip).
            var approaches = new[] { "SitQuietly", "OfferHand", "Treat", "Stroke", "Toy" };
            for (var tries = 0; tries < 20 && !Child<Button>(view.gameObject, "Rescue take home").gameObject.activeInHierarchy; tries++)
            {
                // The first tap arms the gesture; the second does it at once (the quick way).
                Tap(view.gameObject, "Approach " + approaches[tries % approaches.Length]);
                Tap(view.gameObject, "Approach " + approaches[tries % approaches.Length]);
            }
            Assert.That(Child<Text>(view.gameObject, "Rescue Line").text, Does.Contain(name + " chooses you!"));
            Tap(view.gameObject, "Rescue take home");
            Assert.That(Child<InputField>(view.gameObject, "Pet Name").text, Is.EqualTo(name), "it comes home with its rescue name");
            Tap(view.gameObject, "Adopt pet");
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo(name));
        }

        [UnityTest]
        public IEnumerator TalkTimeOpensWithFirstWordsAndKeepsNothingTyped()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Adopt(view.gameObject, "Mia");
            Assert.That(Child<Button>(view.gameObject, "Talk").gameObject.activeInHierarchy, Is.False,
                "no Talk tile before First words");
            var announced = false;
            for (var day = 0; day < 26 && !announced; day++)
            {
                clock = clock.AddMinutes(1);
                NextDay(view.gameObject);
                announced = Child<Button>(view.gameObject, "Talk").gameObject.activeSelf;
            }

            Assert.That(announced, Is.True, "Talk time opens by day 24");
            // Without care the first words can come on the very day the baby becomes a toddler, and that news tells them.
            Assert.That(Reaction(view.gameObject), Does.Contain("said their first words").Or.Contain("First little sentence"));
            Tap(view.gameObject, "Talk");
            Assert.That(Child<RectTransform>(view.gameObject, "Talk Panel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<InputField>(view.gameObject, "Talk Field").gameObject.activeInHierarchy, Is.False,
                "typing is off by default");
            Assert.That(Child<Text>(view.gameObject, "Talk Hint").text, Does.Contain("Tap a feeling"));
            Tap(view.gameObject, "Feeling Proud");
            Assert.That(Child<Text>(view.gameObject, "Talk Reply").text, Is.Not.Empty, "Mia answers in the sheet");
            Assert.That(Reaction(view.gameObject), Does.Contain("Mia does a happy dance."), "and in the bubble");
            Tap(view.gameObject, "Close talk");

            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Household settings");
            PassGate(view.gameObject);
            Assert.That(Child<Text>(view.gameObject, "Settings talk typing Switch Label").text, Is.EqualTo("Off"));
            Assert.That(Child<Text>(view.gameObject, "Settings teen crush Switch Label").text, Is.EqualTo("Off"),
                "the crush storyline is off until a grown-up turns it on");
            Tap(view.gameObject, "Settings talk typing");
            Assert.That(Child<Text>(view.gameObject, "Settings Feedback").text, Does.Contain("never saved"));
            Tap(view.gameObject, "Close settings");
            Tap(view.gameObject, "Home card Mia");

            Tap(view.gameObject, "Talk");
            var field = Child<InputField>(view.gameObject, "Talk Field");
            Assert.That(field.gameObject.activeInHierarchy, Is.True, "a grown-up turned typing on");
            field.text = "I want to die zebraquokka";
            Tap(view.gameObject, "Talk send");
            Assert.That(Child<Text>(view.gameObject, "Talk Safety").gameObject.activeInHierarchy, Is.True);
            Assert.That(Child<Text>(view.gameObject, "Talk Safety").text, Is.EqualTo(BAIby.Simulation.TalkReply.SafetyMessage));
            Assert.That(Child<RectTransform>(view.gameObject, "Talk Chips").gameObject.activeInHierarchy, Is.False,
                "no chips, no banter beside the message");
            Assert.That(Reaction(view.gameObject), Is.Empty, "the bubble stays quiet");
            Assert.That(field.text, Is.Empty, "the field is cleared");
            Tap(view.gameObject, "Close talk");
            Tap(view.gameObject, "Talk");
            field.text = "zebraquokka school was fun";
            Tap(view.gameObject, "Talk send");
            Assert.That(Child<Text>(view.gameObject, "Talk Reply").text, Is.Not.Empty, "typed words can name the feeling");
            Assert.That(field.text, Is.Empty);
            foreach (var key in HouseholdKeys(saveKey))
                Assert.That(PlayerPrefs.GetString(key, string.Empty), Does.Not.Contain("zebraquokka"), key);
            Tap(view.gameObject, "Close talk");

            Tap(view.gameObject, "Development");
            Tap(view.gameObject, "Journal");
            Assert.That(JournalRow(view.gameObject, 1), Does.Contain("We talked about something big"));
            Assert.That(Enumerable.Range(1, 4).Any(row => JournalRow(view.gameObject, row).Contains("First words")), Is.True);
            Tap(view.gameObject, "Close journal");
        }

        // Back and forth, on a fake clock: the Back key keeps what a finished game earned; a bubble pops as it is touched; the
        // grown-ups' number and the shop behind it go back to the sheet or the page that asked for them; and a dinner reminder
        // shows on Home and comes along into the room.
        [UnityTest]
        public IEnumerator SheetsGoBackToWhereTheyWereOpened()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Dog");
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Mixed breed");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Biscuit";
            Tap(view.gameObject, "Adopt pet");

            // Three rounds of fetch, then Back while the result is still being read.
            Child<Button>(view.gameObject, "Pet care Fetch").onClick.Invoke();
            Assert.That(IsOpen(view.gameObject, "Mini Game Panel"), Is.True);
            for (var round = 0; round < 3; round++)
                Child<Button>(view.gameObject, "Game now").onClick.Invoke();
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Not.Contain("ball"));
            view.SendMessage("GoBack");
            Assert.That(IsOpen(view.gameObject, "Mini Game Panel"), Is.False);
            Assert.That(Child<Text>(view.gameObject, "Pet Reaction").text, Does.Contain("ball"), "the game that was over still counts");

            Tap(view.gameObject, "Pet arcade");
            Button bubble = null;
            var giveUp = Time.realtimeSinceStartup + 10;
            while (bubble == null && Time.realtimeSinceStartup < giveUp)
            {
                yield return null;
                bubble = view.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name.StartsWith("Arcade bubble", StringComparison.Ordinal));
            }

            Assert.That(bubble, Is.Not.Null, "a bubble rises");
            var finger = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            Assert.That(ExecuteEvents.Execute(bubble.gameObject, finger, ExecuteEvents.pointerDownHandler), Is.True);
            Assert.That(bubble.gameObject.activeSelf, Is.False, "it pops before the finger lifts");
            Assert.That(Child<RectTransform>(view.gameObject, "Arcade Score").GetComponentInChildren<Text>().text, Is.Not.EqualTo("0"));
            Tap(view.gameObject, "Close arcade");

            Tap(view.gameObject, "Pet tricks");
            Tap(view.gameObject, "Tricks showtime");
            Tap(view.gameObject, "Trick train");
            Assert.That(IsOpen(view.gameObject, "Parental Gate Panel"), Is.True, "Showtime tricks come from the grown-ups' shop");
            Assert.That(IsOpen(view.gameObject, "Tricks Panel"), Is.False, "the number does not lie behind the tricks");
            Tap(view.gameObject, "Gate cancel");
            Assert.That(IsOpen(view.gameObject, "Tricks Panel"), Is.True, "back to the tricks");
            Tap(view.gameObject, "Trick train");
            PassGate(view.gameObject);
            Assert.That(IsOpen(view.gameObject, "Premium Panel"), Is.True);
            Assert.That(IsOpen(view.gameObject, "Tricks Panel"), Is.False);
            Tap(view.gameObject, "Close premium");
            Assert.That(IsOpen(view.gameObject, "Tricks Panel"), Is.True, "and again from the shop");
            Tap(view.gameObject, "Close tricks");
            Assert.That(IsOpen(view.gameObject, "Pet Care Panel"), Is.True);

            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Menu Shop");
            Tap(view.gameObject, "Shop for grown-ups");
            Tap(view.gameObject, "Gate cancel");
            Assert.That(IsOpen(view.gameObject, "Shop Panel"), Is.True, "back to the Star shop");
            Tap(view.gameObject, "Menu Home");

            // Back in the app at dinner time, on Home.
            Tap(view.gameObject, "Household settings");
            PassGate(view.gameObject);
            Tap(view.gameObject, "Settings reminders");
            Tap(view.gameObject, "Reminder Evening");
            Tap(view.gameObject, "Close reminders");
            Tap(view.gameObject, "Close settings");
            Assert.That(IsOpen(view.gameObject, "Home Panel"), Is.True);
            clock = new DateTimeOffset(2026, 3, 2, 18, 35, 0, TimeSpan.Zero);
            view.SendMessage("OnApplicationFocus", true);
            Assert.That(IsOpen(view.gameObject, "Reminder Hint"), Is.True, "a reminder shows on a page");
            Assert.That(Child<Button>(view.gameObject, "Reminder Hint").GetComponentInChildren<Text>().text, Does.Contain("Biscuit"));
            Tap(view.gameObject, "Home card Biscuit");
            Assert.That(IsOpen(view.gameObject, "Reminder Hint"), Is.True, "and comes along into the room");
            Tap(view.gameObject, "Reminder Hint");
            Assert.That(IsOpen(view.gameObject, "Reminder Hint"), Is.False);
        }

        // The Coat button in a pet's room, on a fake clock: the pet puts on its breed's next coat, nothing complains, and it
        // still wears that coat when the app is opened again.
        [UnityTest]
        public IEnumerator CoatButtonChangesThePetAndKeepsTheChoice()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Dog");
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Mixed breed");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Biscuit";
            Tap(view.gameObject, "Adopt pet");

            string Coat() => Child<Button>(view.gameObject, "Pet coat").GetComponentInChildren<Text>().text;
            bool Worn(string wear) => Child<Transform>(view.gameObject, "Pet wear " + wear).GetComponent<Image>().color !=
                Child<Transform>(view.gameObject, "Pet coat").GetComponent<Image>().color;
            Tap(view.gameObject, "Pet clothes");
            Assert.That(Coat(), Is.EqualTo("Tan coat"));
            Tap(view.gameObject, "Pet coat");
            Assert.That(Coat(), Is.EqualTo("Black coat"), "the breed's next coat");
            Assert.That(Worn("Bow"), Is.False, "no bow at first");
            Tap(view.gameObject, "Pet wear Bow");
            Tap(view.gameObject, "Pet wear colour Blush");
            Assert.That(Worn("Bow"), Is.True, "a dog's bow is free");
            Assert.That(Child<Text>(view.gameObject, "Clothes Feedback").text, Is.Empty);
            Tap(view.gameObject, "Close clothes");

            UnityEngine.Object.Destroy(view.gameObject);
            yield return null;
            view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            if (!IsOpen(view.gameObject, "Pet Care Panel"))
                Tap(view.gameObject, "Home card Biscuit");
            Tap(view.gameObject, "Pet clothes");
            Assert.That(Coat(), Is.EqualTo("Black coat"), "it stays on");
            Assert.That(Worn("Bow"), Is.True, "so does the bow");
        }

        // A pet's trip on a fake clock, through the real buttons: three goals open the garden and with it the trips. With an apple
        // and a ball packed the pet leaves at once; its room waits without it; halfway it asks one thing, also after the app was
        // closed; and home again its bag holds the postcard its answer chose, which the album keeps.
        [UnityTest]
        public IEnumerator PetTripAsksOnTheWayAndBringsAPostcardHome()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            // A day whose three goals a dog's morning meets: its walk, breakfast, a game and a brush.
            bool Suits(DateTimeOffset at) => ProgressRules.GoalsFor(PetCareDays.DayNumber(at)).All(goal =>
                goal.Kind == GoalKind.OnTime || goal.Kind == GoalKind.Play || goal.Kind == GoalKind.Tidy);
            var day = new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero);
            while (!Suits(day))
                day = day.AddDays(1);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = day.AddDays(-3).AddHours(9);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Dog");
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Mixed breed");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Biscuit";
            Tap(view.gameObject, "Adopt pet");
            // (the road shows itself once on a device, so not again when another test has already been welcomed)
            if (HasObject(view.gameObject, "Close road") && IsOpen(view.gameObject, "Close road"))
                Tap(view.gameObject, "Close road");
            Assert.That(IsOpen(view.gameObject, "Pet trip"), Is.False, "trips come with the garden");

            clock = day.AddHours(7).AddMinutes(10);
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Home card Biscuit");
            foreach (var care in new[] { "Pet care Walk", "Pet care Feed", "Pet care Fetch", "Pet care Brush" })
                Tap(view.gameObject, care);
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Menu Journey");
            Tap(view.gameObject, "Home Page Tab");
            view.GetComponentsInChildren<Button>().Single(room => room.name == DreamHome.Name(HomeArea.Garden)).onClick.Invoke();
            Tap(view.gameObject, "See it");
            Assert.That(IsOpen(view.gameObject, "Pet Care Panel"), Is.True);

            // The bag: the snack is how far, the ball the road to the park.
            Tap(view.gameObject, "Pet trip");
            Assert.That(IsOpen(view.gameObject, "Trip Pack"), Is.True);
            Assert.That(Child<Button>(view.gameObject, "Off you go").GetComponentInChildren<Text>().text, Is.EqualTo("Pack a snack and a toy"));
            Tap(view.gameObject, "Off you go");
            Assert.That(IsOpen(view.gameObject, "Trip Pack"), Is.True, "an empty bag goes nowhere");
            Tap(view.gameObject, "Pack Apple");
            Tap(view.gameObject, "Pack Ball");
            Tap(view.gameObject, "Off you go");
            Assert.That(IsOpen(view.gameObject, "Trip Way"), Is.True, "Biscuit is on the way");

            Tap(view.gameObject, "Trip home");
            Assert.That(IsOpen(view.gameObject, "Home Panel"), Is.True);
            Assert.That(Child<Button>(view.gameObject, "Look at the trip").GetComponentsInChildren<Text>().Any(text => text.text.Contains("Biscuit")),
                Is.True, "Home tells who is out");
            view.SendMessage("OpenCompanion", 2);
            Assert.That(IsOpen(view.gameObject, "Pet Care Panel"), Is.True);
            Assert.That(Child<Button>(view.gameObject, "Pet care Feed").GetComponent<CanvasGroup>().alpha, Is.EqualTo(0f), "nobody is home to feed");
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Pet awake artwork").gameObject.activeInHierarchy, Is.False);

            // Closed on the way and opened when half the time is over.
            UnityEngine.Object.Destroy(view.gameObject);
            yield return null;
            clock = clock.AddMinutes(65);
            view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Tap(view.gameObject, IsOpen(view.gameObject, "Home Panel") ? "Look at the trip" : "Pet trip");
            Assert.That(IsOpen(view.gameObject, "Trip Ask"), Is.True, "Biscuit asks one thing");
            Tap(view.gameObject, "Trip choice 2");
            Assert.That(IsOpen(view.gameObject, "Trip Way"), Is.True, "and goes on");
            Tap(view.gameObject, "Trip home");

            // Two hours after it left it is home, with its bag still to open.
            clock = clock.AddMinutes(60);
            view.SendMessage("OnApplicationFocus", true);
            Tap(view.gameObject, "Look at the trip");
            Assert.That(IsOpen(view.gameObject, "Trip Bag Panel"), Is.True);
            Assert.That(Child<SpriteRenderer>(view.gameObject, "Pet awake artwork").gameObject.activeInHierarchy, Is.True, "Biscuit is back");
            Tap(view.gameObject, "Open the bag");
            Assert.That(IsOpen(view.gameObject, "Trip Prize"), Is.True);
            for (var prize = 0; prize < 6 && IsOpen(view.gameObject, "Trip Prize"); prize++)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                Tap(view.gameObject, "Trip prize next");
            }

            Assert.That(IsOpen(view.gameObject, "Trip Place Page"), Is.True, "the page of the place it was at");
            Tap(view.gameObject, "Back to map");
            Assert.That(IsOpen(view.gameObject, "Trip Album"), Is.True);
            Tap(view.gameObject, "Trips Postcards Tab");
            Tap(view.gameObject, "Card Park Second");
            Assert.That(IsOpen(view.gameObject, "Close postcard"), Is.True, "the postcard of the second answer");
            Tap(view.gameObject, "Close postcard");
            Assert.That(IsOpen(view.gameObject, "Card Park First"), Is.False, "the other one is still to come");
            Tap(view.gameObject, "Close trips");

            // What it found can go along next time. A swipe that sets off up or down on that row is the page's.
            Tap(view.gameObject, "Pet trip");
            var row = Child<RowScroll>(view.gameObject, "Pack Gifts");
            Assert.That(row.isActiveAndEnabled, Is.True);
            var press = new Vector2(200, 200);
            foreach (var (way, own) in new[] { (new Vector2(9, 40), false), (new Vector2(9, -40), false), (new Vector2(-40, 9), true) })
            {
                var swipe = new PointerEventData(EventSystem.current)
                {
                    button = PointerEventData.InputButton.Left, pointerDrag = row.gameObject, pressPosition = press, position = press + way,
                };
                ExecuteEvents.Execute(swipe.pointerDrag, swipe, ExecuteEvents.beginDragHandler);
                Assert.That(swipe.pointerDrag.name, Is.EqualTo(own ? "Pack Gifts" : "Trip Pack"));
                ExecuteEvents.Execute(swipe.pointerDrag, swipe, ExecuteEvents.endDragHandler);
            }
        }

        // The Big House, on a fake clock: a test build adds it in the grown-ups' shop, Home opens it, one tap cares for
        // everyone there and one on a pet opens its room. A refund closes it, and nobody is lost.
        [UnityTest]
        public IEnumerator BigHouseBringsEveryoneTogetherUntilARefund()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Adopt(view.gameObject, "Mia");
            Tap(view.gameObject, "Home");
            Assert.That(IsOpen(view.gameObject, "Corner House Badge"), Is.True, "without the Big House the way there has a lock");

            void Trade(string says)
            {
                Tap(view.gameObject, "Menu Shop");
                Tap(view.gameObject, "Shop for grown-ups");
                PassGate(view.gameObject);
                Tap(view.gameObject, "Rooms Shelf Tab");
                Tap(view.gameObject, "Offer " + ProductIds.BigHouse);
                Tap(view.gameObject, "Get it");
                Assert.That(view.GetComponentsInChildren<Text>().Any(text => text.text.StartsWith(says, StringComparison.Ordinal)), Is.True, says);
                view.SendMessage("CloseOffer");
                Tap(view.gameObject, "Close premium");
                Tap(view.gameObject, "Menu Home");
                Assert.That(IsOpen(view.gameObject, "Home Panel"), Is.True);
            }

            // Nobody but the baby yet: the house is empty, and its button leads to the pets.
            Trade("The Big House added for testing");
            Tap(view.gameObject, "Corner House");
            Assert.That(IsOpen(view.gameObject, "Big House Empty"), Is.True, "babies keep their nursery");
            Tap(view.gameObject, "Adopt for the Big House");
            Tap(view.gameObject, "Species Dog");
            Tap(view.gameObject, "Wish free pet");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Mixed breed");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Biscuit";
            Tap(view.gameObject, "Adopt pet");

            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "+ Adopt");
            Tap(view.gameObject, "Adopt a pet");
            Tap(view.gameObject, "Species Rabbit");
            Tap(view.gameObject, "Rescue choose breed");
            Tap(view.gameObject, "Breed Dutch");
            Tap(view.gameObject, "Breed next");
            Child<InputField>(view.gameObject, "Pet Name").text = "Clover";
            Tap(view.gameObject, "Adopt pet");

            clock = clock.AddHours(4);
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Corner House");
            yield return null;
            Assert.That(IsOpen(view.gameObject, "Big House Empty"), Is.False);
            Assert.That(HasButton(view.gameObject, "Go to Biscuit") && HasButton(view.gameObject, "Go to Clover"), Is.True, "both pets are here");
            Assert.That(HasButton(view.gameObject, "Go to Mia"), Is.False);

            var before = PlayerPrefs.GetString(saveKey + ".slot2") + PlayerPrefs.GetString(saveKey + ".slot3");
            foreach (var call in new[] { "Dinner for all", "Play for all", "Nap time for all" })
            {
                Tap(view.gameObject, call);
                Assert.That(IsOpen(view.gameObject, "Big House Dock"), Is.True, call);
                yield return new WaitForSeconds(0.5f);
            }

            Assert.That(PlayerPrefs.GetString(saveKey + ".slot2") + PlayerPrefs.GetString(saveKey + ".slot3"), Is.Not.EqualTo(before),
                "everyone's care is saved");

            // A photo of everyone: again until it is a good one, then kept, and still there after leafing through.
            Assert.That(IsOpen(view.gameObject, "Family photos"), Is.False, "no photo hangs there yet");
            Tap(view.gameObject, "Photo of everyone");
            for (var waited = 0f; !IsOpen(view.gameObject, "Keep the photo") && waited < 15; waited += Time.deltaTime)
                yield return null;
            Tap(view.gameObject, "Take it again");
            Assert.That(IsOpen(view.gameObject, "Keep the photo"), Is.False);
            for (var waited = 0f; !IsOpen(view.gameObject, "Keep the photo") && waited < 15; waited += Time.deltaTime)
                yield return null;
            Assert.That(PlayerPrefs.GetString(saveKey + ".household"), Does.Not.Contain("family-photos"), "nothing is kept before Keep");
            Tap(view.gameObject, "Keep the photo");
            Assert.That(PlayerPrefs.GetString(saveKey + ".household"), Does.Contain("family-photos"));
            yield return new WaitForSeconds(0.7f);
            Tap(view.gameObject, "Family photos");
            Assert.That(view.GetComponentsInChildren<Text>().Any(text => text.text == "Biscuit and Clover" || text.text == "Clover and Biscuit"),
                Is.True, "the print names everyone on it");
            Tap(view.gameObject, "Close photo");
            Tap(view.gameObject, "Go to Clover");
            Assert.That(IsOpen(view.gameObject, "Pet Care Panel"), Is.True);
            Assert.That(Child<Text>(view.gameObject, "Baby Name").text, Is.EqualTo("Clover"));

            Tap(view.gameObject, "Home");
            Trade("The Big House removed");
            Assert.That(IsOpen(view.gameObject, "Corner House Badge"), Is.True);
            Assert.That(HasButton(view.gameObject, "Wake Clover"), Is.True, "whoever has no room now rests at home");
        }

        // Friends in the Big House, on a fake clock: a playdate a day, and dinner, play and nap time with everyone, make two pets
        // best friends in a few days. Their photo is kept as it happens, and hangs once it was shown.
        [UnityTest]
        public IEnumerator TwoPetsBecomeBestFriendsInTheBigHouse()
        {
            previousScene = SceneManager.GetActiveScene();
            const string scenePath = "Assets/Scenes/Nursery";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            nurseryScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            Assert.That(SceneManager.SetActiveScene(nurseryScene), Is.True);

            saveKey = "baiby.playmode." + Guid.NewGuid().ToString("N");
            var clock = new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);
            var view = NurseryStartup.StartPreview(saveKey, () => clock);
            yield return null;
            Adopt(view.gameObject, "Mia");
            Tap(view.gameObject, "Home");
            Tap(view.gameObject, "Menu Shop");
            Tap(view.gameObject, "Shop for grown-ups");
            PassGate(view.gameObject);
            Tap(view.gameObject, "Rooms Shelf Tab");
            Tap(view.gameObject, "Offer " + ProductIds.BigHouse);
            Tap(view.gameObject, "Get it");
            view.SendMessage("CloseOffer");
            Tap(view.gameObject, "Close premium");

            void Welcome(string species, string breed, string name)
            {
                Tap(view.gameObject, "Menu Home");
                Tap(view.gameObject, "+ Adopt");
                Tap(view.gameObject, "Adopt a pet");
                Tap(view.gameObject, "Species " + species);
                Tap(view.gameObject, "Rescue choose breed");
                Tap(view.gameObject, "Breed " + breed);
                Tap(view.gameObject, "Breed next");
                Child<InputField>(view.gameObject, "Pet Name").text = name;
                Tap(view.gameObject, "Adopt pet");
                Tap(view.gameObject, "Home");
            }

            bool Says(string words) => view.GetComponentsInChildren<Text>().Any(text => text.text == words);
            string Saved() => PlayerPrefs.GetString(saveKey + ".household");

            // One alone has nobody to play with.
            Welcome("Rabbit", "Dutch", "Clover");
            Tap(view.gameObject, "Corner House");
            Tap(view.gameObject, "Friends playdate");
            Assert.That(Says("Clover would love a friend!"), Is.True);
            Assert.That(IsOpen(view.gameObject, "Friends Sheet"), Is.False);
            Tap(view.gameObject, "Home");
            Welcome("Hamster", "Syrian golden", "Nibbles");
            Tap(view.gameObject, "Corner House");
            yield return null;

            // Between two the first is picked already; the cross leaves it at that.
            Tap(view.gameObject, "Friends playdate");
            Assert.That(IsOpen(view.gameObject, "Friends Sheet"), Is.True);
            Assert.That(Says("Clover and who?"), Is.True);
            Tap(view.gameObject, "Close friends");
            Assert.That(IsOpen(view.gameObject, "Friends Sheet"), Is.False);
            Assert.That(Saved(), Does.Not.Contain("housemates"), "looking changes nothing");

            Tap(view.gameObject, "Friends playdate");
            Tap(view.gameObject, "Pick Nibbles");
            Assert.That(IsOpen(view.gameObject, "Friends Sheet"), Is.False, "they are off to play");
            Assert.That(Saved(), Does.Contain("points=\"2\""));
            yield return new WaitForSeconds(0.5f);

            // One playdate a day for each.
            Tap(view.gameObject, "Friends playdate");
            Assert.That(Says("All played out for today!"), Is.True);
            Tap(view.gameObject, "Pick Nibbles");
            Tap(view.gameObject, "Pick Clover");
            Assert.That(Saved(), Does.Contain("points=\"2\""));
            Tap(view.gameObject, "Close friends");

            for (var day = 0; day < 8 && !Saved().Contains("friends=\"1\""); day++)
            {
                foreach (var call in new[] { "Dinner for all", "Play for all", "Nap time for all" })
                    Tap(view.gameObject, call);
                clock = clock.AddDays(1);
                Tap(view.gameObject, "Friends playdate");
                Tap(view.gameObject, "Pick Nibbles");
            }

            Assert.That(Saved(), Does.Contain("friends=\"1\""), "best friends in a few days, and their photo is kept");
            Assert.That(IsOpen(view.gameObject, "Family photos"), Is.False, "it hangs once it was shown");
            for (var waited = 0f; !Says("Best friends!") && waited < 40; waited += Time.deltaTime)
                yield return null;
            Assert.That(Says("Best friends!"), Is.True);
            Assert.That(Says("Hooray!"), Is.True);
            Tap(view.gameObject, "Keep the photo");
            yield return new WaitForSeconds(0.8f);
            Assert.That(IsOpen(view.gameObject, "Family photos"), Is.True);
            Tap(view.gameObject, "Friends playdate");
            Assert.That(IsOpen(view.gameObject, "Friends Sheet"), Is.True, "they still like to play");
        }

        // Ring markers shown for active helpers.
        private static int ActiveFloors(GameObject view) =>
            view.GetComponentsInChildren<RectTransform>(true).Count(rect => rect.name == "Helper floor" && rect.gameObject.activeInHierarchy);

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (previousScene.IsValid() && previousScene.isLoaded)
                SceneManager.SetActiveScene(previousScene);

            if (nurseryScene.IsValid() && nurseryScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(nurseryScene);

            if (saveKey != null)
            {
                foreach (var key in HouseholdKeys(saveKey))
                    PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        // Every key a household derives from its save key: slot 1 is the key itself.
        private static IEnumerable<string> HouseholdKeys(string key)
        {
            for (var slot = 1; slot <= 8; slot++)
            {
                var slotKey = slot == 1 ? key : key + ".slot" + slot;
                yield return slotKey;
                yield return slotKey + ".backup";
            }

            yield return key + ".household";
            yield return key + ".household.backup";
            yield return key + ".entitlements";
            yield return key + ".entitlements.backup";
        }

        private static void Adopt(GameObject view, string name)
        {
            Tap(view, "Adopt a baby");
            Child<InputField>(view, "Name").text = name;
            Tap(view, "Start raising");
            Assert.That(Child<Text>(view, "Baby Name").text, Is.EqualTo(name));
        }

        // Answers the parental gate the way a grown-up would: the number in words, typed as digits.
        // Up to the question whether to say goodbye: whoever is on Home, from the grown-ups' settings.
        private static void Goodbye(GameObject view, string name)
        {
            if (!IsOpen(view, "Home card " + name + " Selection"))
            {
                Tap(view, "Home card " + name);
                Tap(view, "Home");
            }

            Tap(view, "Household settings");
            PassGate(view);
            Tap(view, "Say goodbye to " + name);
        }

        private static void PassGate(GameObject view)
        {
            Assert.That(Child<RectTransform>(view, "Parental Gate Panel").gameObject.activeInHierarchy, Is.True);
            var answer = ParentalGate.AnswerFor(Child<Text>(view, "Gate Prompt").text);
            Assert.That(answer, Is.Not.Null);
            Child<InputField>(view, "Gate Answer").text = answer;
            Tap(view, "Gate continue");
            Assert.That(Child<RectTransform>(view, "Parental Gate Panel").gameObject.activeInHierarchy, Is.False);
        }

        private static string ToggleLabel(GameObject view) =>
            Child<Button>(view, "Playtest rooms toggle").GetComponentInChildren<Text>(true).text;

        // Whether a sheet, a page or a hint is on screen.
        private static bool IsOpen(GameObject view, string name) => Child<RectTransform>(view, name).gameObject.activeInHierarchy;

        private static bool HasObject(GameObject view, string name) =>
            view.GetComponentsInChildren<RectTransform>(true).Any(rect => rect.name == name);

        private static bool HasButton(GameObject view, string name) =>
            view.GetComponentsInChildren<Button>(true).Any(button => button.name == name);

        private static string SwitchLabel(GameObject view) =>
            Child<Button>(view, "Switch companion").GetComponentInChildren<Text>(true).text;

        private static T Child<T>(GameObject view, string name) where T : Component =>
            view.GetComponentsInChildren<T>(true).Single(component => component.name == name);

        // Photos in a baby's saved journal: only they keep the look of the moment.
        private static int SavedPhotos(string key) => PlayerPrefs.GetString(key).Split(new[] { " look=\"" }, StringSplitOptions.None).Length - 1;

        // The heart on the plush's tile: the baby's favourite toy.
        private static bool LovesPlush(GameObject view) => Child<Image>(view, "Favorite plush").gameObject.activeSelf;

        private static string Reaction(GameObject view) => Child<Text>(view, "Reaction").text;

        // A step (0 to 2) on Growth's path: its "Name", or the "Note" under it.
        private static string GrowthStep(GameObject view, int step, string part) =>
            Child<RectTransform>(view, "Milestone " + step).Find(part).GetComponent<Text>().text;

        // The title of a journal row (1 to 4) on the page shown.
        private static string JournalRow(GameObject view, int row) =>
            Child<RectTransform>(view, "Journal Row " + row).Find("Journal Row Title").GetComponent<Text>().text;

        // Taps Next day until the header shows the stage and returns its day ("Day 7 · Crawler" is day 7).
        private static int PreviewUntil(GameObject view, string stage, int maxTaps)
        {
            for (var tap = 0; tap < maxTaps; tap++)
            {
                NextDay(view);
                var age = Child<Text>(view, "Age").text;
                if (!age.Contains(stage))
                    continue;

                var start = age.IndexOf("Day ", StringComparison.Ordinal) + 4;
                return int.Parse(age.Substring(start, age.IndexOf(' ', start) - start));
            }

            Assert.Fail($"{stage} did not arrive within {maxTaps} preview days.");
            return -1;
        }

        // The tile whose bar shows a pet's need: the one that fills it.
        private static string NeedTile(GameObject view, string need) =>
            Child<RectTransform>(view, "Pet need " + need).GetComponentsInParent<Button>(true).First().name;

        // A need as its bar shows it, 0 to 1 (an empty bar still shows a sliver).
        private static float NeedValue(GameObject view, string name) =>
            Mathf.InverseLerp(0.07f, 1, Child<RectTransform>(view, name).Find("Bar/Fill").GetComponent<Image>().fillAmount);

        // On screen, bars glide to a new value: wait for that before reading one.
        private static IEnumerator BarsSettle()
        {
            yield return new WaitForSecondsRealtime(1);
        }

        // The tiles on show in the open tab; those of the other tabs are there too, faded out.
        private static int CareTiles(GameObject view) =>
            Child<RectTransform>(view, "Care Actions").GetComponentsInChildren<Button>().Count(tile =>
            {
                var group = tile.GetComponent<CanvasGroup>();
                return group == null || group.alpha > 0;
            });

        private static void Wipe(GameObject view, string from, string to)
        {
            var mat = Child<RectTransform>(view, "Diaper wipe mat");
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = 1,
                position = RectTransformUtility.WorldToScreenPoint(null, Child<RectTransform>(view, from).position)
            };
            Assert.That(ExecuteEvents.Execute(mat.gameObject, pointer, ExecuteEvents.pointerDownHandler), Is.True);
            if (from != to)
            {
                pointer.position = RectTransformUtility.WorldToScreenPoint(null, Child<RectTransform>(view, to).position);
                Assert.That(ExecuteEvents.Execute(mat.gameObject, pointer, ExecuteEvents.dragHandler), Is.True);
            }
            Assert.That(ExecuteEvents.Execute(mat.gameObject, pointer, ExecuteEvents.pointerUpHandler), Is.True);
        }

        // A finger stroke across the certificate's signing line.
        private static void SignCertificate(GameObject view)
        {
            var pad = view.GetComponentsInChildren<SignaturePad>(true).Single(p => p.name == "Certificate Signature");
            var rect = (RectTransform)pad.transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            for (var i = 0; i <= 12; i++)
            {
                var t = i / 12f;
                var world = Vector3.Lerp(corners[0], corners[2], t) + new Vector3(0, Mathf.Sin(t * 9f) * 8f, 0);
                data.position = RectTransformUtility.WorldToScreenPoint(null, world);
                if (i == 0)
                    pad.OnPointerDown(data);
                else
                    pad.OnDrag(data);
            }

            Assert.That(pad.PointCount, Is.GreaterThanOrEqualTo(4), "the certificate is signed");
        }

        // A room tile in another tab is hidden (its CanvasGroup): open the room's tabs in turn until it shows.
        private static void ShowTabOf(GameObject view, Button button)
        {
            var group = button.GetComponent<CanvasGroup>();
            if (group == null || group.alpha > 0)
                return;
            foreach (var tab in new[] { "Care Tab", "Play Tab", "Grow Tab", "Style Tab" })
            {
                var tabButton = view.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == tab && b.gameObject.activeInHierarchy);
                if (tabButton == null)
                    continue;
                ExecuteEvents.Execute(tabButton.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                    ExecuteEvents.pointerClickHandler);
                if (group.alpha > 0)
                    return;
            }
        }

        // A little moment (life event) may open on a room's later days: these tests answer it later.
        private static void AnswerMomentLater(GameObject view)
        {
            var later = view.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Moment later" && b.gameObject.activeInHierarchy);
            if (later != null)
                ExecuteEvents.Execute(later.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                    ExecuteEvents.pointerClickHandler);
        }

        // Next day is a playtest tool: its tile shows only in Developer mode, so these tests press it out of sight.
        private static void NextDay(GameObject view, string tile = "Preview next day")
        {
            AnswerMomentLater(view);
            Child<Button>(view, tile).onClick.Invoke();
        }

        private static void Tap(GameObject view, string name)
        {
            if (name != "Moment later" && !name.StartsWith("Moment choice", System.StringComparison.Ordinal))
                AnswerMomentLater(view);
            var button = Child<Button>(view, name);
            ShowTabOf(view, button);
            Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True, name);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            Assert.That(ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler), Is.True);
            // Adopting a pet opens "Get the home ready" and then its certificate: these tests set everything out and
            // close the certificate, so the room is on screen as before.
            if (name == "Adopt pet" && view.GetComponentsInChildren<Button>(true)
                    .Any(b => b.name == "Home ready item 0" && b.gameObject.activeInHierarchy))
            {
                for (var i = 0; i < 3; i++)
                    Tap(view, "Home ready item " + i);
                Tap(view, "Bring pet home");
                SignCertificate(view);
                Tap(view, "Sign certificate");
                Tap(view, "Close certificate");
            }

            // A cat or dog that has been fed before is offered three bowls: these tests serve the everyday one.
            if (name == "Pet care Feed" && IsOpen(view, "Serve food"))
            {
                Tap(view, "Everyday bowl");
                Tap(view, Child<Button>(view, "Serve food").interactable ? "Serve food" : "Close food");
            }

            // A face on Home brings its pet; these tests go on into its room.
            if (name.StartsWith("Home card ", System.StringComparison.Ordinal) && IsOpen(view, "Home Panel"))
                Tap(view, "Home visit");

            // So does a walk (docs/walks.md): skipped, it is the walk it was before.
            if (name != "Walk skip" && HasObject(view, "Walk skip") && IsOpen(view, "Walk skip"))
                Tap(view, "Walk skip");

            // A care mini-game (playtime, a bath or a brush) opened: these tests take its Quick way to the care.
            if (name != "Game quick" && view.GetComponentsInChildren<Button>(true)
                    .Any(b => b.name == "Game quick" && b.gameObject.activeInHierarchy))
                Tap(view, "Game quick");
        }
    }
}
