using System.Linq;
using System.Windows.Input;
using System.Windows.Media;

namespace BowCursor
{
    // One open gallery keeps the current and previous colors. Cache only
    // frozen artwork and small cursor resources, never native handles.
    internal sealed class GalleryArt
    {
        internal readonly Palette Color;
        internal readonly DrawingImage[] Images;
        byte[][] resources;
        int pixels;

        internal GalleryArt(Palette color, bool icons)
        {
            Color = color;
            Images = icons
                ? IconArt.Roles.Select(key => IconArt.Preview(key, color, 54)).ToArray()
                : Role.Gallery.Select(role => role.Draw(color)).ToArray();
        }

        internal Cursor Pointer(int index, int size)
        {
            if (size != pixels)
            {
                pixels = size;
                // Don't retain several megabytes at large accessibility sizes.
                resources = size <= 96 ? new byte[Role.Gallery.Length][] : null;
            }
            var data = resources?[index];
            if (data == null)
            {
                data = CursorFiles.PreviewBytes(Role.Gallery[index], Images[index], size);
                if (resources != null) resources[index] = data;
            }
            return CursorFiles.Preview(data, size);
        }
    }
}
