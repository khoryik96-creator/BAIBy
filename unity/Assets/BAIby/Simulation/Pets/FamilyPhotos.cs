using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // The face one makes at the moment of the click. Saved with the photo. (No happy squint: it would look like a blink.)
    public enum PhotoFace { Smile = 1, Wow = 2, Blink = 3, Asleep = 4 }

    // One pet as it was when a family photo was taken: it stays so there, whatever it wears later and wherever it lives then.
    public sealed class PhotoPet
    {
        public PhotoPet(string name, PetAppearance look, PetStage stage, PhotoFace face)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A photo names everyone in it.", nameof(name));
            if (!Enum.IsDefined(typeof(PetStage), stage))
                throw new ArgumentOutOfRangeException(nameof(stage));
            if (!Enum.IsDefined(typeof(PhotoFace), face))
                throw new ArgumentOutOfRangeException(nameof(face));
            Name = name;
            Look = look ?? throw new ArgumentNullException(nameof(look));
            Stage = stage;
            Face = face;
        }

        public string Name { get; }
        public PetAppearance Look { get; }
        public PetStage Stage { get; }
        public PhotoFace Face { get; }

        // It missed the moment.
        public bool Missed => Face == PhotoFace.Blink || Face == PhotoFace.Asleep;
    }

    // A family photo from the Big House: who was in it, in the order they stood (PhotoPlan.LineUp), and when. No picture is
    // kept, only this: it is drawn again each time, as a journal's photos and postcards are.
    public sealed class FamilyPhoto
    {
        public const int Most = 6;

        public FamilyPhoto(long at, IEnumerable<PhotoPet> pets, bool bestFriends = false)
        {
            if (at <= 0 || at > DateTimeOffset.MaxValue.UtcTicks)
                throw new ArgumentOutOfRangeException(nameof(at));
            Pets = (pets ?? throw new ArgumentNullException(nameof(pets))).ToList().AsReadOnly();
            if (Pets.Count == 0 || Pets.Count > Most || Pets.Contains(null))
                throw new ArgumentException("A family photo is of one to six pets.", nameof(pets));
            if (bestFriends && Pets.Count != 2)
                throw new ArgumentException("Best friends are two.", nameof(pets));
            At = at;
            BestFriends = bestFriends;
        }

        // In UTC ticks.
        public long At { get; }
        public IReadOnlyList<PhotoPet> Pets { get; }
        // Two that became best friends that day (Housemates): it came by itself, on pink paper.
        public bool BestFriends { get; }

        // Whoever blinked or slept, or null when everyone looked.
        public PhotoPet Spoiler => Pets.FirstOrDefault(pet => pet.Missed);

        // All six places filled and every eye open: it is printed in gold.
        public bool IsGolden => Pets.Count == Most && Spoiler == null;

        // One in three has someone who blinks or falls asleep, a sleepy one before the others, so taking another is worth it.
        // After two of those in a row (`spoilt`) the next is a good one. A poorly pet only smiles.
        private const double SpoiltShare = 1 / 3.0;
        private const int SpoiltInARow = 2;

        public static PhotoFace[] Faces(IReadOnlyList<(bool Sleepy, bool Poorly)> pets, int spoilt, Random dice)
        {
            if (pets == null)
                throw new ArgumentNullException(nameof(pets));
            if (dice == null)
                throw new ArgumentNullException(nameof(dice));
            var faces = new PhotoFace[pets.Count];
            for (var i = 0; i < faces.Length; i++)
                faces[i] = dice.NextDouble() < .4 && !pets[i].Poorly ? PhotoFace.Wow : PhotoFace.Smile;

            var well = Enumerable.Range(0, faces.Length).Where(i => !pets[i].Poorly).ToList();
            if (well.Count == 0 || spoilt >= SpoiltInARow || dice.NextDouble() >= SpoiltShare)
                return faces;
            var tired = well.Where(i => pets[i].Sleepy).ToList();
            var one = tired.Count > 0 ? tired[dice.Next(tired.Count)] : well[dice.Next(well.Count)];
            faces[one] = dice.NextDouble() < (pets[one].Sleepy ? .75 : .25) ? PhotoFace.Asleep : PhotoFace.Blink;
            return faces;
        }
    }

    // The family photos a household has kept, the newest first. Immutable.
    public sealed class FamilyAlbum
    {
        // Past this the oldest makes room, one of best friends only when there is no other. The newest is always kept.
        public const int Size = 24;
        // How many a day count towards the day's stars and goals.
        public const int CountedPerDay = 3;

        public static readonly FamilyAlbum Empty = new FamilyAlbum(null);

        public FamilyAlbum(IEnumerable<FamilyPhoto> photos)
        {
            var all = (photos ?? Array.Empty<FamilyPhoto>()).Where(photo => photo != null).OrderByDescending(photo => photo.At).ToList();
            Photos = all.Take(1).Concat(all.Skip(1).OrderByDescending(photo => photo.BestFriends).Take(Size - 1))
                .OrderByDescending(photo => photo.At).ToList().AsReadOnly();
        }

        public IReadOnlyList<FamilyPhoto> Photos { get; }
        public bool IsEmpty => Photos.Count == 0;

        public FamilyAlbum With(FamilyPhoto photo) =>
            new FamilyAlbum(new[] { photo ?? throw new ArgumentNullException(nameof(photo)) }.Concat(Photos));
    }
}
