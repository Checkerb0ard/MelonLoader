using MelonLoader.Modules;
using System.Collections.Generic;

[assembly: MelonLoader.PatchShield]

namespace MelonLoader.CompatibilityLayers
{
    internal class SLZ_Module : MelonModule
    {
        private static bool HasGotLoadingSceneIndex = false;
        private static int LoadingSceneIndex = -9;

        private static Dictionary<string, int> CompatibleGames = new Dictionary<string, int>
        {
            ["BONELAB"] = 0,
            ["BONEWORKS"] = 0
        };

        public override void OnInitialize()
        {
            if (!CompatibleGames.ContainsKey(InternalUtils.UnityInformationHandler.GameName))
                return;

            MelonEvents.OnSceneWasLoaded.Subscribe(OnSceneLoad, int.MinValue);
            MelonEvents.OnSceneWasInitialized.Subscribe(OnSceneInit, int.MinValue);
        }

        private static void OnSceneLoad(int buildIndex, string name)
        {
            if (HasGotLoadingSceneIndex)
            {
                if (buildIndex == LoadingSceneIndex)
                    PreSceneEvent();
                return;
            }

            if (buildIndex == 0)
                return;

            HasGotLoadingSceneIndex = true;
            LoadingSceneIndex = buildIndex;
            PreSceneEvent();
        }

        private static void OnSceneInit(int buildIndex, string name)
        {
            if (!HasGotLoadingSceneIndex
                || (buildIndex != LoadingSceneIndex)
                || (PendingSceneInits == 0))
                return;

            PostSceneEvent();
            MelonBase.SendMessageAll("OnLoadingScreen");
            MelonBase.SendMessageAll($"{InternalUtils.UnityInformationHandler.GameName}_OnLoadingScreen");
        }

        private static MelonEvent<int, string>.MelonEventSubscriber[] SceneInitBackup;

        // Several matching scenes can load before the first one is initialized (Addressables scenes all share build index -1)
        // Only the first load may take the backup, and only the last init may restore it
        private static int PendingSceneInits = 0;

        private static void PreSceneEvent()
        {
            if (PendingSceneInits++ > 0)
                return;

            SceneInitBackup = MelonEvents.OnSceneWasInitialized.GetSubscribers();
            MelonEvents.OnSceneWasInitialized.UnsubscribeAll();
            MelonEvents.OnSceneWasInitialized.Subscribe(OnSceneInit, int.MinValue);
        }
        private static void PostSceneEvent()
        {
            if (--PendingSceneInits > 0)
                return;

            MelonEvents.OnSceneWasInitialized.UnsubscribeAll();
            foreach (var sub in SceneInitBackup)
                MelonEvents.OnSceneWasInitialized.Subscribe(sub.del, sub.priority, sub.unsubscribeOnFirstInvocation);
            SceneInitBackup = null;
        }
    }
}