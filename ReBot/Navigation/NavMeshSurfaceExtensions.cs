using System.Reflection;
using Unity.AI.Navigation;

namespace ReBot.Navigation;

internal static class NavMeshSurfaceExtensions
{
    private static readonly FieldInfo navMeshSurfaceGenerateLinksField = typeof(NavMeshSurface).GetField("m_GenerateLinks", BindingFlags.NonPublic | BindingFlags.Instance);

    extension(NavMeshSurface surface)
    {
        public bool generateLinks
        {
            get
            {
                return (bool)navMeshSurfaceGenerateLinksField.GetValue(surface);
            }
            set
            {
                navMeshSurfaceGenerateLinksField.SetValue(surface, value);
            }
        }
    }
}
