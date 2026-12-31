using System;
using System.Linq;
using System.Windows.Media;

namespace BowCursor
{
    internal sealed class Collection
    {
        public readonly string Id, Title;
        public readonly Palette[] Variants;
        public readonly Func<Palette, ImageSource> Banner;
        public readonly Action<Role, Ink> Draw;

        public Collection(string id, string title, Func<Palette, ImageSource> banner, Action<Role, Ink> draw,
            params Palette[] variants)
        {
            Id = id; Title = title; Banner = banner; Draw = draw; Variants = variants;
            foreach (var p in Variants) p.Owner = this;
        }
    }

    internal static class Catalog
    {
        // IDs are durable. Changing an existing ID would break installed file paths.
        public static readonly Collection[] Collections = {
            new Collection("kitty-v1","Hello Kitty",Ink.Cover,(role,ink)=>role.PaintKitty(ink),
            new Palette("berry", Strings.Strawberry, "#FF578A", "#DB275E", "#FFABC6", "#FFD3E1", "#FFF0F5"),
            new Palette("cherry", Strings.Cherry, "#F3394C", "#CA1231", "#FF9299", "#FFCECF", "#FFF0ED"),
            new Palette("peach", Strings.Peach, "#FF9753", "#CD501E", "#FFC290", "#FFDDC4", "#FFF3E8"),
            new Palette("mint", Strings.Mint, "#35C6AA", "#087E72", "#8FE8D3", "#BBF1E6", "#ECFFF8"),
            new Palette("sky", Strings.Sky, "#52A5FF", "#1C6BCD", "#97D2FF", "#C7E4FF", "#EEF7FF"),
            new Palette("lilac", Strings.Lilac, "#AC7BFF", "#7C42D3", "#D1B3FF", "#E0D2FF", "#F5EFFF"))
        };

        public static readonly Palette[] Palettes = Collections.SelectMany(c => c.Variants).ToArray();

        public static IGrouping<Collection, Palette>[] Search(string text, Func<Collection, bool> include)
        {
            var words = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return Collections.Where(include).SelectMany(c => c.Variants)
                .Where(p => words.All(word =>
                    (p.Owner.Title + " " + p.ColorName.Russian + " " + p.ColorName.English + " " + p.Key).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
                .GroupBy(p => p.Owner).ToArray();
        }
    }
}
