using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What the CoreUI group holds, by the path the game asks for it ("UI/Img/ui_hero"). One asset to load at the start brings the group in, and after
    /// that nothing that draws a menu has to wait. Written by KageEditor.ContentGroups before each content build. In the Editor nobody reads it.
    /// </summary>
    public sealed class CoreIndex : ScriptableObject
    {
        public string[] paths;
        public Object[] assets;

        internal Dictionary<string, Object> ByPath()
        {
            var found = new Dictionary<string, Object>(paths.Length);
            for (int i = 0; i < paths.Length; i++) if (assets[i] != null) found[paths[i]] = assets[i];
            return found;
        }
    }
}
