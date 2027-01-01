using System;
using System.Linq;

namespace BowCursor
{
    internal sealed class Collection
    {
        public readonly string Id, Keywords;
        public readonly Phrase Name;
        public string Title => Name.Text;
        public readonly Palette[] Variants;
        public readonly PackArt Art;

        public Collection(string id, Phrase name, PackArt art, string keywords,
            params Palette[] variants)
        {
            Id = id; Name = name; Art = art; Keywords = keywords; Variants = variants;
            foreach (var p in Variants) p.Owner = this;
        }
    }

    internal static class Catalog
    {
        // IDs are durable. Changing an existing ID would break installed file paths.
        public static readonly Collection[] Collections = {
            new Collection("kitty-v1", "Hello Kitty", new HelloKittyArt(), "хелло китти хеллоу санрио sanrio",
            new Palette("berry", Strings.Strawberry, "#FF578A", "#DB275E", "#FFABC6", "#FFD3E1", "#FFF0F5"),
            new Palette("cherry", Strings.Cherry, "#F3394C", "#CA1231", "#FF9299", "#FFCECF", "#FFF0ED"),
            new Palette("peach", Strings.Peach, "#FF9753", "#CD501E", "#FFC290", "#FFDDC4", "#FFF3E8"),
            new Palette("mint", Strings.Mint, "#35C6AA", "#087E72", "#8FE8D3", "#BBF1E6", "#ECFFF8"),
            new Palette("sky", Strings.Sky, "#52A5FF", "#1C6BCD", "#97D2FF", "#C7E4FF", "#EEF7FF"),
            new Palette("lilac", Strings.Lilac, "#AC7BFF", "#7C42D3", "#D1B3FF", "#E0D2FF", "#F5EFFF")),

            new Collection("kittyapp-v1", "KittyApp", new KittyAppArt(), "kittyex playerok котёнок котенок котик киттиапп маскот kitten cat chrome gothic готика",
                new Palette("silver", new Phrase("Серебро", "Silver"), "#C1CEE4", "#61718F", "#F8FCFF", "#E2E9F5", "#F8FAFF", "#F32946"),
                new Palette("ruby", new Phrase("Рубин", "Ruby"), "#FF3556", "#AB103A", "#FF9FA9", "#FFD3DD", "#FFF4F6", "#E2EBFF")),

            new Collection("dota-v1", "Dota 2", new DotaArt(), "dota2 дота дота2 древние руны ancients defense",
                new Palette("dire", new Phrase("Силы Тьмы", "Dire"), "#FF5636", "#9B1C1B", "#FFB381", "#FFD2A0", "#FFF4D9", "#F8B24D"),
                new Palette("radiant", new Phrase("Силы Света", "Radiant"), "#3CDBB0", "#126856", "#AEFFCF", "#BFFFE0", "#EFFFF4", "#F5C561")),

            new Collection("valorant-v1", "VALORANT", new ValorantArt(), "валорант валик valo riot райот агент agent прицел",
                new Palette("spike", new Phrase("Спайк", "Spike"), "#FF4655", "#B32646", "#FFB9AD", "#FFDBD5", "#FFF4EC", "#5BF8E2"),
                new Palette("wind", new Phrase("Попутный ветер", "Tailwind"), "#44E4DF", "#14698A", "#ADFFF5", "#CDFAFF", "#F1FEFF", "#FF5C74")),

            new Collection("koi-v1", new Phrase("Сад кои", "Koi Garden"), new KoiArt(), "рыба карп пруд япония лотос сад fish carp japan lotus pond",
                new Palette("vermilion", new Phrase("Киноварь", "Vermilion"), "#FF7553", "#BC3337", "#FFB48C", "#FFD3B8", "#FFF4E4", "#45D9BD"),
                new Palette("indigo", new Phrase("Индиго", "Indigo"), "#6F89EF", "#374690", "#B6CDFF", "#D0DFFF", "#F2F5FF", "#FFB444"))
        };

        public static readonly Palette[] Palettes = Collections.SelectMany(c => c.Variants).ToArray();

        public static IGrouping<Collection, Palette>[] Search(string text, Func<Collection, bool> include)
        {
            var words = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return Collections.Where(include).SelectMany(c => c.Variants)
                .Where(p => words.All(word =>
                    (p.Owner.Name.Russian + " " + p.Owner.Name.English + " " + p.Owner.Keywords + " " +
                     p.ColorName.Russian + " " + p.ColorName.English + " " + p.Key).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
                .GroupBy(p => p.Owner).ToArray();
        }
    }
}
