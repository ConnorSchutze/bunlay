using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Bunlay.Core.Characters;

namespace Bunlay.App.Characters;

/// <summary>Cuts a character's sheets into single-frame bitmaps. A
/// mirrored direction comes from a horizontal flip of its drawn
/// opposite.</summary>
internal sealed class SpriteSheet
{
    private readonly Dictionary<(string Animation, string Direction, int Frame),
        BitmapSource> _frames = [];

    public SpriteSheet(CharacterManifest manifest)
    {
        foreach ((string name, AnimationSpec animation) in manifest.Animations)
        {
            BitmapImage sheet = new();
            sheet.BeginInit();
            sheet.UriSource = new Uri(animation.Sheet);
            sheet.CacheOption = BitmapCacheOption.OnLoad;
            sheet.EndInit();
            sheet.Freeze();

            for (int row = 0; row < animation.Directions.Count; row++)
            {
                for (int column = 0; column < animation.Frames; column++)
                {
                    CroppedBitmap frame = new(sheet, new Int32Rect(
                        column * manifest.FrameWidth,
                        row * manifest.FrameHeight,
                        manifest.FrameWidth,
                        manifest.FrameHeight));
                    frame.Freeze();
                    _frames[(name, animation.Directions[row], column)] = frame;
                }
            }

            if (animation.MirroredDirection is string mirrored)
            {
                string source = mirrored == "left" ? "right" : "left";
                ScaleTransform flip = new(-1, 1);
                for (int column = 0; column < animation.Frames; column++)
                {
                    TransformedBitmap frame = new(_frames[(name, source, column)], flip);
                    frame.Freeze();
                    _frames[(name, mirrored, column)] = frame;
                }
            }
        }
    }

    /// <summary>Selects 1 frame image.</summary>
    /// <returns>The bitmap for the animation, direction, and frame.</returns>
    /// <exception cref="KeyNotFoundException">The character has no such
    /// frame.</exception>
    public ImageSource Frame(string animation, string direction, int index) =>
        _frames[(animation, direction, index)];
}
