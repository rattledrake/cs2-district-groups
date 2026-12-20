using Game;
using Game.Prefabs;

namespace DistrictGroups
{
    // Lists the mod among the rewards of the milestone that unlocks districts.
    public partial class MilestoneRewardSystem : GameSystemBase
    {
        // Names the mod's entry in the milestone rewards, which the game also looks its display text up by.
        public const string kFeatureName = "DistrictGroups";

        private const string kDistrictFeatureName = "District Area";
        private const string kFeatureIcon = "coui://" + Mod.kIconHost + "/mod-icon-color.svg";

        // Places the mod right after the game's own district entry, which has a priority of 0.
        private const int kFeaturePriority = 1;

        private PrefabSystem m_PrefabSystem;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            Enabled = false;
        }

        protected override void OnUpdate() { }

        /*
            The game loads its own prefabs alongside mods, so the district feature is only certain to exist
            once the world is ready. No city can load before then, so each one still sees the mod's entry.
        */
        protected override void OnWorldReady()
        {
            base.OnWorldReady();

            PrefabID districtFeatureId = new PrefabID(nameof(FeaturePrefab), kDistrictFeatureName);
            if (!m_PrefabSystem.TryGetPrefab(districtFeatureId, out PrefabBase districtFeature))
            {
                Mod.log.Warn($"District feature not found, the mod will not be listed as a milestone reward; prefab:{districtFeatureId}");
                return;
            }

            FeaturePrefab feature = PrefabBase.Create<FeaturePrefab>(kFeatureName);

            UIObject uiObject = feature.AddComponent<UIObject>();
            uiObject.m_Icon = kFeatureIcon;
            uiObject.m_Priority = kFeaturePriority;

            // Requiring the feature rather than a milestone follows districts wherever the game unlocks them.
            Unlockable unlockable = feature.AddComponent<Unlockable>();
            unlockable.m_RequireAll = new[] { districtFeature };
            unlockable.m_RequireAny = new PrefabBase[0];

            if (!m_PrefabSystem.AddPrefab(feature))
            {
                Mod.log.Warn("Mod feature could not be registered, the mod will not be listed as a milestone reward;");
                return;
            }

            Mod.log.Debug($"Registered milestone reward; prefab:{feature.GetPrefabID()}");
        }
    }
}
