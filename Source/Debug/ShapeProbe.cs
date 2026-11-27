using System.Text;

namespace Nikke
{
    /// <summary>
    /// Reports the inventory grid size and the shape the game derived for an item.
    ///
    /// A mod item's footprint comes from opaque pixels / UISettings.gridSize, so
    /// "my 48x48 icon shows as 2x2 instead of 3x3" can only be answered by the
    /// runtime value of gridSize - the guide's example (64) and the constructor
    /// default (16) are not necessarily what the running game uses.
    /// </summary>
    internal static class ShapeProbe
    {
        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("GRID / SHAPE PROBE");

            try
            {
                UISettings settings = UISettings.current;
                sb.AppendLine("  UISettings.current.gridSize = " + (settings == null ? "null" : settings.gridSize.ToString()));
            }
            catch (System.Exception ex)
            {
                sb.AppendLine("  gridSize read failed: " + ex.Message);
            }

            foreach (string id in new[] { "nk_broken_core", "nk_core_dust" })
            {
                try
                {
                    GameItem item = DirectoryMaster.Item(id);
                    if (item == null)
                    {
                        sb.AppendLine("  " + id + ": not registered");
                        continue;
                    }

                    GridShape shape = item.shape;
                    sb.AppendLine("  " + id + ": rect=" + item.spritePath + " shape="
                                  + (shape == null ? "null" : shape.width + "x" + shape.height)
                                  + " spritePath=" + item.spritePath);
                    item.Destroy();
                }
                catch (System.Exception ex)
                {
                    sb.AppendLine("  " + id + ": " + ex.Message);
                }
            }

            Log.Info(sb.ToString());
            Toast.Show("Grid/shape probe written to the log");
        }
    }
}