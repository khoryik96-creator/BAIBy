using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // A pet the household helped find a family, as it hangs on the rescue center's photo wall.
    public sealed class ShelterPhoto
    {
        public PetBreed Breed { get; }
        public PetCoat Coat { get; }
        public string Name { get; }

        public ShelterPhoto(PetBreed breed, PetCoat coat, string name)
        {
            Breed = breed;
            Coat = coat;
            Name = string.IsNullOrWhiteSpace(name) ? "Friend" : name.Trim();
        }
    }

    // The household's volunteering at Little Paws Rescue: pets helped so far, visits to the pet staying there now and who
    // that is, the last day of a visit, the newest photos on the wall, and the titles already celebrated. Immutable.
    public sealed class ShelterRecord
    {
        public ShelterRecord(int helped, int visits, long lastDay, IEnumerable<ShelterPhoto> wall, int titles, RescueCandidate guest = null)
        {
            Helped = Math.Max(0, helped);
            Visits = Math.Max(0, Math.Min(Shelter.VisitsToHome - 1, visits));
            LastDay = lastDay;
            Wall = (wall ?? Array.Empty<ShelterPhoto>()).Where(photo => photo != null).Take(Shelter.WallSize).ToList().AsReadOnly();
            Titles = Math.Max(0, Math.Min(Shelter.Titles.Count, titles));
            Guest = Visits > 0 ? guest : null;
        }

        public int Helped { get; }
        public int Visits { get; }
        public long LastDay { get; }
        // Newest first.
        public IReadOnlyList<ShelterPhoto> Wall { get; }
        public int Titles { get; }
        // The pet visited so far, kept until it finds a family. None before its first visit.
        public RescueCandidate Guest { get; }
        public bool IsEmpty => Helped == 0 && Visits == 0 && LastDay == long.MinValue && Wall.Count == 0 && Titles == 0;

        public static readonly ShelterRecord Empty = new ShelterRecord(0, 0, long.MinValue, null, 0);
    }

    public enum VisitResult { Visited, FoundFamily, AlreadyToday }

    // The rescue center (docs/ui-and-progression-plan.md, long-term goals). One visit a day: a meet-and-greet with the
    // pet staying at the rescue. After three visits (on three days, in a row or not) it is ready, and a family takes it
    // home; its photo goes on the wall and the next pet arrives. Titles come at 1, 3, 6 and 10 pets helped, each with a
    // few stars once. Nothing lapses: a missed day only means the next visit is another day.
    public static class Shelter
    {
        public const int VisitsToHome = 3;
        public const int WallSize = 12;

        public static readonly IReadOnlyList<(int Helped, string Name, int Stars)> Titles = Array.AsReadOnly(new[]
        {
            (1, "Kind helper", 15), (3, "Foster friend", 25), (6, "Rescue hero", 40), (10, "Shelter of the year", 60),
        });

        // The species of the pet staying now: cats, dogs, rabbits and hamsters in turn (a fish has no meet-and-greet).
        public static Species GuestSpecies(int helped)
        {
            var order = new[] { Species.Cat, Species.Dog, Species.Rabbit, Species.Hamster };
            return order[Math.Max(0, helped) % order.Length];
        }

        // A seed for the pet staying now. From its first visit on, the record keeps who it is (ShelterRecord.Guest): the
        // breeds to pick from may change before its last.
        public static long GuestSeed(int helped) => 7919L * (Math.Max(0, helped) + 1) + 17;

        public static bool CanVisit(ShelterRecord record, long day) => record.LastDay == long.MinValue || day > record.LastDay;

        // A finished visit with `guest`: counts it, and on the third the guest finds a family and joins the wall.
        public static (ShelterRecord Record, VisitResult Result) Visit(ShelterRecord record, long day, RescueCandidate guest)
        {
            record = record ?? ShelterRecord.Empty;
            if (!CanVisit(record, day))
                return (record, VisitResult.AlreadyToday);
            var visits = record.Visits + 1;
            if (visits < VisitsToHome)
                return (new ShelterRecord(record.Helped, visits, day, record.Wall, record.Titles, guest), VisitResult.Visited);
            var wall = new List<ShelterPhoto>
            {
                guest == null ? new ShelterPhoto(PetBreed.DomesticShorthair, PetCoat.Cream, "Friend") : new ShelterPhoto(guest.Breed, guest.Coat, guest.Name),
            };
            wall.AddRange(record.Wall);
            return (new ShelterRecord(record.Helped + 1, 0, day, wall, record.Titles), VisitResult.FoundFamily);
        }

        // The next title reached and not yet celebrated, if any.
        public static (int Helped, string Name, int Stars)? TitleWaiting(ShelterRecord record) =>
            record.Titles < Titles.Count && record.Helped >= Titles[record.Titles].Helped ? Titles[record.Titles] : ((int, string, int)?)null;

        // Celebrates every title reached and not yet celebrated: their stars together (0 when none waits), the newest
        // title's name, and the record after.
        public static (ShelterRecord Record, int Stars, string Title) Celebrate(ShelterRecord record)
        {
            var stars = 0;
            string name = null;
            while (TitleWaiting(record) is (int, string, int) title)
            {
                record = new ShelterRecord(record.Helped, record.Visits, record.LastDay, record.Wall, record.Titles + 1, record.Guest);
                stars += title.Item3;
                name = title.Item2;
            }

            return (record, stars, name);
        }

        // The title held now (the last celebrated), or null before the first.
        public static string TitleNow(ShelterRecord record) => record.Titles > 0 ? Titles[record.Titles - 1].Name : null;

        // The next title to work toward, if any.
        public static (int Helped, string Name, int Stars)? NextTitle(ShelterRecord record)
        {
            foreach (var title in Titles)
                if (title.Helped > record.Helped)
                    return title;
            return null;
        }
    }
}
