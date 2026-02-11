#if UNITY_EDITOR
using UnityEditor.AddressableAssets.Build;
using UnityEditor;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEngine;
using UnityEngine.AddressableAssets.Initialization;
using UnityEditor.AddressableAssets.Settings;

namespace Arbelos.BuildUtility.Editor
{
    [CreateAssetMenu(fileName = "CustomBuildScriptPacked.asset", menuName = "Addressables/Content Builders/Custom Build Script")]
    public class CustomAddressableBuild : BuildScriptPackedMode
    {
        protected override TResult BuildDataImplementation<TResult>(AddressablesDataBuilderInput builderInput)
        {
            var friendlyBuildTargetName = Utilities.GetFriendlyBuildTarget();
            AddressablesRuntimeProperties.SetPropertyValue("AzureFriendlyBuildTarget", friendlyBuildTargetName);
            
            return base.BuildDataImplementation<TResult>(builderInput);
        }
    }
}
#endif
