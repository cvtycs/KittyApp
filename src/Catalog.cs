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
        public bool HasTheme { get; private set; } = true;

        public static Collection Pair(string id, Phrase name, PackArt art, string keywords, Palette color) =>
            new Collection(id, name, art, keywords, color) { HasTheme = false };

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
                new Palette("silver", new Phrase("Серебро", "Silver"), "#C1CEE4", "#61718F", "#F8FCFF", "#E2E9F5", "#F8FAFF", "#FF91D5"),
                new Palette("ruby", new Phrase("Розовый кварц", "Rose Quartz"), "#FF94D8", "#B4459A", "#FFDBF5", "#FFE1F4", "#FFFAFD", "#E2EBFF", "pink розовый пинк")),

            new Collection("dota-v1", "Dota 2", new DotaArt(), "dota2 дота дота2 древние руны ancients defense",
                new Palette("dire", new Phrase("Силы Тьмы", "Dire"), "#BA74FF", "#682CAA", "#EDC2FF", "#F0D8FF", "#FCF2FF", "#FFCF68", "фиолетовый violet purple"),
                new Palette("radiant", new Phrase("Силы Света", "Radiant"), "#3CDBB0", "#126856", "#AEFFCF", "#BFFFE0", "#EFFFF4", "#F5C561", "зелёный зеленый green")),

            new Collection("valorant-v1", "VALORANT", new ValorantArt(), "валорант валик valo riot райот агент agent прицел",
                new Palette("spike", new Phrase("Спайк", "Spike"), "#FF70CE", "#B43993", "#FFB6EA", "#FFDEF3", "#FFF2FB", "#5BF8E2", "pink розовый пинк"),
                new Palette("wind", new Phrase("Попутный ветер", "Tailwind"), "#44E4DF", "#14698A", "#ADFFF5", "#CDFAFF", "#F1FEFF", "#FF95D8", "бирюзовый cyan teal")),

            new Collection("koi-v1", new Phrase("Сад кои", "Koi Garden"), new KoiArt(), "рыба карп пруд япония лотос сад fish carp japan lotus pond",
                new Palette("vermilion", new Phrase("Сакура", "Sakura"), "#FF9DD4", "#BE529C", "#FFD1EE", "#FFDDF0", "#FFF2FB", "#45D9BD", "pink розовый пинк"),
                new Palette("indigo", new Phrase("Индиго", "Indigo"), "#6F89EF", "#374690", "#B6CDFF", "#D0DFFF", "#F2F5FF", "#FFCB64", "синий blue")),

            new Collection("orbit-v1", new Phrase("Орбита", "Orbit"), new OrbitArt(), "космос планета звёзды звезды космонавт ракета космический space astronaut stars rocket saturn",
                new Palette("nebula", new Phrase("Туманность", "Nebula"), "#A77AFE", "#5534AD", "#E0BBFF", "#D5D5FF", "#F8F1FF", "#75F8FA", "фиолетовый violet purple"),
                new Palette("eclipse", new Phrase("Затмение", "Eclipse"), "#FFCC53", "#AA7029", "#FFE79C", "#FFEABC", "#FFF4DB", "#99F5FF", "жёлтый желтый золотой yellow gold")),

            Collection.Pair("mono-v1", new Phrase("Моно", "Mono"), new MonoArt(), "минимализм минималистичный минимал чб чёрно-белый черно-белый монохром minimal minimalist monochrome b&w black and white black-and-white",
                new Palette("ink", new Phrase("Тушь", "Ink"), "#FFFFFF", "#090909", "#EAEAEA", "#F8F8F8", "#FFFFFF", "#FFFFFF", "белый белая чёрный черный")),

            Collection.Pair("pixel-v1", new Phrase("Пиксель", "Pixel Quest"), new PixelArt(), "ретро 8-bit 8bit аркада игра слайм пиксели pixelart arcade slime retro game",
                new Palette("lime", new Phrase("Лайм", "Lime"), "#A2FA78", "#27866B", "#D1FF99", "#A7FAE7", "#EEFFF4", "#FF85CD", "зелёный зеленый неон green neon")),

            Collection.Pair("honey-v1", new Phrase("Пчёлка", "Honeybee"), new HoneyArt(), "пчелка пчела пчёлы пчелы пчёлки мёд мед соты ромашки цветы луг bee honeycomb daisy flowers meadow",
                new Palette("nectar", new Phrase("Нектар", "Nectar"), "#FFCF43", "#B67825", "#FFE991", "#FFF1B8", "#FFFBE6", "#88EAC3", "жёлтый желтый золотой yellow gold")),

            Collection.Pair("frost-v1", new Phrase("Иней", "Frost"), new FrostArt(), "льдинка лёд лед ледяной снежинка снег зима кристалл север сияние ice snow winter crystal snowflake glacier aurora",
                new Palette("polar", new Phrase("Полярная ночь", "Polar Night"), "#68DAFF", "#265AA8", "#D1F8FF", "#C0EAFF", "#F4FEFF", "#C6ABFF", "синий голубой бирюзовый blue cyan")),

            Collection.Pair("mixtape-v1", new Phrase("Микстейп", "Mixtape"), new MixtapeArt(), "музыка винил плёнка пленка кассета аудио ретро синтвейв наушники плеер эквалайзер synthwave tape cassette player vinyl music audio",
                new Palette("neon", new Phrase("Неон", "Neon"), "#F780F1", "#803CC8", "#FFCAFC", "#E8D6FF", "#FFF3FF", "#5CF3EF", "розовый pink фиолетовый фуксия сиреневый purple fuchsia")),

            Collection.Pair("panda-v1", new Phrase("Панда", "Panda"), new PandaArt(), "панда мишка бамбук листва лапки лес мята bear forest paws bamboo mint leaves",
                new Palette("matcha", new Phrase("Матча", "Matcha"), "#91E3AA", "#2B7758", "#E0FFB1", "#C7F1DC", "#F5FFF3", "#FFABDA", "зелёный зеленый мятный green sage"))
        };

        public static readonly Palette[] Palettes = Collections.SelectMany(c => c.Variants).ToArray();

        public static IGrouping<Collection, Palette>[] Search(string text, Func<Collection, bool> include)
        {
            var words = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return Collections.Where(include).SelectMany(c => c.Variants)
                .Where(p => words.All(word =>
                    (p.Owner.Name.Russian + " " + p.Owner.Name.English + " " + p.Owner.Keywords + " " +
                     p.ColorName.Russian + " " + p.ColorName.English + " " + p.Keywords + " " + p.Key).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
                .GroupBy(p => p.Owner).ToArray();
        }
    }
}
