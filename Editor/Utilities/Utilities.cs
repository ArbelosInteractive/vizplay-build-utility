


using UnityEditor;

namespace Arbelos.BuildUtility
{
    static class Utilities
    {
        public static string GetFriendlyBuildTarget()
        {
            switch (EditorUserBuildSettings.activeBuildTarget)
            {
                case BuildTarget.Android:
                    {
                        return "android";
                    }
                case BuildTarget.iOS:
                    {
                        return "ios";
                    }
                case BuildTarget.StandaloneLinux64:
                    {
                        return "standalonelinux64";
                    }
                case BuildTarget.StandaloneOSX:
                    {
                        return "standaloneosx";
                    }
                case BuildTarget.StandaloneWindows64:
                    {
                        return "standalonewindows64";
                    }
                case BuildTarget.WebGL:
                    {
                        return "webgl";
                    }
                default:
                    return "android";

            }
        }

    }
}
