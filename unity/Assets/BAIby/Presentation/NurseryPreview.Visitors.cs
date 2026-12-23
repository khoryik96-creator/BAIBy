using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Presentation
{
    // Neighbourhood cats (NeighbourCats): now and then, while you are in an awake cat's room, one of the eight cats from
    // down the street wanders in to see it, mostly ones the household has not met yet. A tap on the visitor says hello:
    // the first time, it joins the album's Cat friends; it walks back out after a while either way.
    public sealed partial class NurseryPreview
    {
        private float nextVisitAt = -1;
        private string visitorHinted;
        private readonly System.Random visitRandom = BAIby.Character.Dice.New();

        // The first visit comes a little while after you sit with your cat; then one every few minutes.
        private const float FirstVisit = 40;
        private const float VisitEvery = 150;

        // A playtest flag on a Web preview URL (?visit=1): the first visit after a few seconds, then one every half minute.
        private bool? quickVisits;

        private bool QuickVisits
        {
            get
            {
                if (quickVisits.HasValue)
                    return quickVisits.Value;
                quickVisits = false;
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
                var url = UnityEngine.Application.absoluteURL ?? string.Empty;
                var at = url.IndexOf("visit=1", System.StringComparison.Ordinal);
                quickVisits = at > 0 && (url[at - 1] == '?' || url[at - 1] == '&');
#endif
                return quickVisits.Value;
            }
        }

        private void UpdateVisitors()
        {
            if (petStage == null || household == null)
                return;
            var now = Time.unscaledTime;
            var pet = view == HouseholdView.PetRoom && !PetIsOut(petSlot) ? FindCompanion(petSlot)?.PetState : null;
            var catHere = pet != null && pet.Species == Species.Cat && petPanel == PetPanel.Care;
            if (!catHere)
            {
                // Out of the room (or busy with a sheet) for good: the visitor heads home and the clock starts again.
                if (view != HouseholdView.PetRoom || pet == null || pet.Species != Species.Cat)
                {
                    petStage.SendVisitorAway();
                    nextVisitAt = -1;
                }

                return;
            }

            if (nextVisitAt < 0)
                nextVisitAt = now + (QuickVisits ? 3 : FirstVisit + (float)visitRandom.NextDouble() * 20);
            if (petStage.Visitor != null)
            {
                if (petStage.VisitorShown && visitorHinted != petStage.Visitor)
                {
                    visitorHinted = petStage.Visitor;
                    // Said in the room's own line, where it stays until the next thing happens, so it isn't missed.
                    PaintPetRoom(NeighbourCats.Met(household.NeighboursMet, visitorHinted)
                        ? $"{visitorHinted} from down the street is back to see {pet.Name}. Tap {visitorHinted} to say hi again."
                        : $"A neighbourhood cat has come to see {pet.Name}! Tap the visitor to say hi.");
                }

                nextVisitAt = now + (QuickVisits ? 30 : VisitEvery + (float)visitRandom.NextDouble() * 120);
                return;
            }

            visitorHinted = null;
            if (now < nextVisitAt || IsSleepy(pet) || IsPoorly(pet))
                return;
            nextVisitAt = now + (QuickVisits ? 30 : VisitEvery + (float)visitRandom.NextDouble() * 120);
            var visitor = PickVisitor();
            if (visitor != null)
                petStage.Invite(visitor, visitRandom.Next());
        }

        // Mostly one not met yet, while there are any; otherwise any of them. Never one with the name of a pet of the
        // household's own (a neighbour called Socks doesn't visit your Socks).
        private string PickVisitor()
        {
            var taken = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var companion in household.Companions)
                taken.Add(companion.Name ?? string.Empty);
            var names = new System.Collections.Generic.List<string>();
            foreach (var name in NeighbourCats.Names)
                if (!taken.Contains(name))
                    names.Add(name);
            if (names.Count == 0)
                return null;
            var unmet = names.FindAll(name => !NeighbourCats.Met(household.NeighboursMet, name));
            if (unmet.Count > 0 && visitRandom.NextDouble() < .75)
                return unmet[visitRandom.Next(unmet.Count)];
            return names[visitRandom.Next(names.Count)];
        }

        // A tap on the visitor: hello, hearts, and the first time, a new cat friend for the album.
        private bool TryGreetVisitor(Vector2 at)
        {
            var name = petStage?.Visitor;
            if (name == null || !petStage.IsOnVisitor(at))
                return false;
            petStage.GreetVisitor();
            FloatHearts(2);
            bool first;
            try
            {
                first = household.MeetNeighbour(name);
            }
            catch (System.Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return true;
            }

            if (first)
            {
                Sfx("chime", 0.8f);
                PaintPetRoom($"You met {name}! {NeighbourCats.Line(name)} Cat friends: " +
                    $"{NeighbourCats.Count(household.NeighboursMet)} of {NeighbourCats.Names.Count} neighbours, in the album.");
            }
            else
            {
                PaintPetRoom($"{name} blinks back at you. Hello again!");
            }

            return true;
        }
    }
}
