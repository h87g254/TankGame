namespace Boomburrow
{
    /// <summary>Draws a terrain field and updates any renderer-side collider.</summary>
    public interface ITerrainRenderer
    {
        void Rebuild(TerrainField field);
    }
}
