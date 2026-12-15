using System;
using Astra.Bridge;
using Astra.Sdk;
using BepInEx;
using UnityEngine;

namespace Astra7DaysToDie
{
    /// <summary>
    /// Astra for 7 Days to Die. The foundation already follows the player, and its colliders keep her out
    /// of the voxel world; this plugin tells it WHO the player is in THIS game, where the game's camera
    /// is, which layers are its ground, and the raw facts of the player's state for her animation set.
    /// Everything of the game is reached by name (Astra.Sdk.GameType): nothing of the game is referenced.
    /// </summary>
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(AstraSdk.Guid, AstraSdk.Dependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        void Awake()
        {
            Setup();
            Logger.LogInfo($"Astra for 7 Days to Die {MyPluginInfo.PLUGIN_VERSION}: player {Game.TypeExists}, "
                + $"ground mask 0x{Game.GroundMask():X8}");
        }

        /// <summary>Where she is: following, waiting, or walking up to the player on her own.</summary>
        static readonly Companion Company = new Companion();

        /// <summary>Astra Link: her look-only tools, the context, and the events (see Link.cs).</summary>
        static Link Bridge;

        static void Setup()
        {
            var astra = AstraSdk.Register(MyPluginInfo.PLUGIN_GUID, "7 Days to Die")
                .DeclareParam("swimming", ParamType.Bool)
                .DeclareParam("underwater", ParamType.Bool)
                .DeclareParam("crouching", ParamType.Bool)
                .DeclareParam("ladder", ParamType.Bool)
                .DeclareParam("in_vehicle", ParamType.Bool);

            // Her size: as tall as 95% of the player's standing height (the player is ~1.8 m).
            astra.Defaults.MatchPlayerHeight = 0.95f;
            // A block is 1 m: the foundation's spaces suit the game's scale.
            astra.Defaults.KeepDistance = 1.6f;
            astra.Defaults.FollowStart = 3.5f;
            astra.Defaults.TeleportDistance = 30f;
            astra.Defaults.MaxSpeed = 6.5f;

            // The layers she walks on and bumps into: the game's own, read from its Constants.
            astra.Defaults.GroundMask = Game.GroundMask();

            // Who she accompanies: the LOCAL player of the world (in multiplayer, you).
            astra.UsePlayer(cam => Game.Player());
            // The camera the player looks through: the local player's own camera.
            astra.UseCamera(() => Game.ViewCamera());
            // The game's sun (null at night: SkyManager's sun intensity goes to zero).
            astra.UseSun(() => Game.Sun());

            // Where she stands: the stock follower, unless the player told her to wait or come.
            astra.UseBrain(Company);

            // Astra's AI: look-only tools, the world's facts, and the events that make her comment.
            // Nothing at all happens here unless Astra started the game with this integration's link.
            Bridge = new Link(astra, Company);
            Bridge.Register();

            // Raw facts for her animation set, every frame. Facts, never decisions.
            astra.OnFrame(f =>
            {
                Bridge.HerFeet = f.Her.Position;
                var p = Game.LastPlayer;
                if (p == null) return;
                f.Params.Set("swimming", Game.InWater(p));
                f.Params.Set("underwater", Game.HeadUnderwater(p));
                f.Params.Set("crouching", Game.Crouching(p));
                f.Params.Set("ladder", Game.OnLadder(p));
                f.Params.Set("in_vehicle", Game.Attached(p));
            });
        }
    }

    /// <summary>
    /// The game, by name. Every lookup is null-safe and cached; a missing one reads as its default and
    /// is listed in <see cref="GameType.Missing"/> (see members.tsv, checked with check-game-members).
    /// </summary>
    static class Game
    {
        static readonly GameType GameManagerT = GameType.Find("GameManager");
        static readonly GameType WorldT = GameType.Find("World");
        static readonly GameType PlayerT = GameType.Find("EntityPlayerLocal");
        static readonly GameType EntityT = GameType.Find("Entity");
        static readonly GameType SkyT = GameType.Find("SkyManager");
        static readonly GameType ConstantsT = GameType.Find("Constants");
        static readonly GameType AliveT = GameType.Find("EntityAlive");
        static readonly GameType BiomeT = GameType.Find("BiomeDefinition");

        static readonly Member<object> World = GameManagerT.Member<object>("World");
        static readonly Member<object> LocalPlayer = WorldT.Member<object>("m_LocalPlayerEntity");
        static readonly Member<Vector3> Position = EntityT.Member<Vector3>("position");
        static readonly Member<Vector3> Rotation = EntityT.Member<Vector3>("rotation");
        static readonly Member<Transform> TransformOf = EntityT.Member<Transform>("transform");
        static readonly Member<bool> Dead = EntityT.Member<bool>("bDead");
        static readonly Member<bool> OnGround = PlayerT.Member<bool>("onGround");
        static readonly Member<bool> InWaterF = PlayerT.Member<bool>("isInWater");
        static readonly Member<bool> HeadUnder = PlayerT.Member<bool>("isHeadUnderwater");
        static readonly Member<bool> CrouchF = PlayerT.Member<bool>("bCrouching");
        static readonly Member<bool> LadderF = PlayerT.Member<bool>("isLadderAttached");
        static readonly Member<object> AttachedF = EntityT.Member<object>("AttachedToEntity");
        static readonly Member<float> HeightF = EntityT.Member<float>("height");
        static readonly Member<Camera> FinalCamera = PlayerT.Member<Camera>("finalCamera");

        // The player's state (EntityAlive's own properties, and its maximums).
        static readonly Member<int> HealthF = AliveT.Member<int>("Health");
        static readonly Member<float> StaminaF = AliveT.Member<float>("Stamina");
        static readonly Member<float> WaterF = AliveT.Member<float>("Water");
        static readonly Member<object> BiomeF = PlayerT.Member<object>("biomeStandingOn");
        static readonly Member<bool> AliveF = AliveT.Member<bool>("bDead");

        // The world's living things, for threats_nearby. EntityAlives is a List<EntityAlive>.
        static readonly Member<object> EntityAlivesF = WorldT.Member<object>("EntityAlives");
        static readonly Member<object> PlayersF = WorldT.Member<object>("Players");

        static readonly Member<string> BiomeName = BiomeT.Member<string>("m_sBiomeName");

        /// <summary>The local player object seen by the last <see cref="Player"/> call.</summary>
        public static object LastPlayer { get; private set; }

        /// <summary>Did the game's types resolve? Logged once at load.</summary>
        public static bool TypeExists => PlayerT.Exists && WorldT.Exists;

        /// <summary>The world of the running game, or null (main menu, loading).</summary>
        static object CurrentWorld()
        {
            var manager = GameManagerT.Static<object>("Instance");
            return manager == null ? null : World.Get(manager);
        }

        /// <summary>Who she accompanies: the local player, null while there is none or they are dead.</summary>
        public static PlayerInfo? Player()
        {
            var world = CurrentWorld();
            var player = world == null ? null : LocalPlayer.Get(world);
            LastPlayer = null;
            if (player == null || Dead.Get(player) || TransformOf.Get(player) == null) return null;
            LastPlayer = player;

            var feet = Position.Get(player);
            var euler = Rotation.Get(player);
            var forward = Quaternion.Euler(0f, euler.y, 0f) * Vector3.forward;
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.forward;

            return new PlayerInfo
            {
                Feet = feet,
                Forward = forward,
                Root = TransformOf.Get(player).gameObject,
                Grounded = OnGround.Get(player),
                // 0 while not standing: the foundation keeps her size and decides nothing from a pose.
                Height = CrouchF.Get(player) ? 0f : HeightF.Get(player),
            };
        }

        /// <summary>The camera the player looks through, or Camera.main.</summary>
        public static Camera ViewCamera()
        {
            var player = LastPlayer;
            var cam = player == null ? null : FinalCamera.Get(player);
            return cam != null ? cam : Camera.main;
        }

        /// <summary>The game's sun; null at night, when it burns at zero.</summary>
        public static Light Sun()
        {
            if (SkyT.Static<float>("sunIntensity") <= 0.01f) return null;
            return SkyT.Static<Light>("sunLight");
        }

        /// <summary>A body's feet (the game's <c>position</c>).</summary>
        public static Vector3 Feet(object body) => Position.Get(body);

        public static bool OnGroundOf(object player) => OnGround.Get(player);

        public static bool InWater(object player) => InWaterF.Get(player);
        public static bool HeadUnderwater(object player) => HeadUnder.Get(player);
        public static bool Crouching(object player) => CrouchF.Get(player);
        public static bool OnLadder(object player) => LadderF.Get(player);
        public static bool Attached(object player) => AttachedF.Get(player) != null;

        public static bool InWorld => CurrentWorld() != null;

        /// <summary>The local player even while dead (Link still answers about them).</summary>
        public static object PlayerAny()
        {
            var world = CurrentWorld();
            var player = world == null ? null : LocalPlayer.Get(world);
            return player != null && TransformOf.Get(player) != null ? player : null;
        }

        public static bool PlayerAlive(object player) => player != null && !AliveF.Get(player);

        /// <summary>The player's health as a percentage of their maximum, or 0.</summary>
        public static int HealthPercent(object player)
        {
            int max = MaxHealth(player);
            return max > 0 ? Mathf.Clamp(Mathf.RoundToInt(HealthF.Get(player) * 100f / max), 0, 100) : 0;
        }

        public static int MaxHealth(object player) => Invoke(player, "GetMaxHealth");

        public static int StaminaPercent(object player)
        {
            int max = Invoke(player, "GetMaxStamina");
            return max > 0 ? Mathf.Clamp(Mathf.RoundToInt(StaminaF.Get(player) * 100f / max), 0, 100) : 0;
        }

        public static int WaterPercent(object player)
        {
            int max = Invoke(player, "GetMaxWater");
            return max > 0 ? Mathf.Clamp(Mathf.RoundToInt(WaterF.Get(player) * 100f / max), 0, 100) : 0;
        }

        /// <summary>A no-argument int method of the game's, by name (a maximum), or 0.</summary>
        static int Invoke(object instance, string method)
        {
            var t = AliveT.ClrType;
            if (instance == null || t == null) return 0;
            try
            {
                var m = t.GetMethod(method, System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                return m != null && m.Invoke(instance, null) is int v ? v : 0;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>The biome name the player stands in, or "unknown" (only the names the schema allows).</summary>
        public static string Biome(object player)
        {
            var biome = player == null ? null : BiomeF.Get(player);
            var name = biome == null ? null : BiomeName.Get(biome);
            switch (name)
            {
                case "pine_forest":
                case "burnt_forest":
                case "desert":
                case "snow":
                case "wasteland":
                case "underwater":
                    return name;
            }
            return "unknown";
        }

        /// <summary>The world's day, or 0.</summary>
        public static int Day => Mathf.Max(0, Mathf.FloorToInt(SkyT.Static<float>("dayCount")));

        /// <summary>The hour of the day, 0..23, from the game's own clock.</summary>
        public static int Hour
        {
            get
            {
                float hours = StaticCall(SkyT, "TimeOfDay");
                return Mathf.Clamp(Mathf.FloorToInt(hours), 0, 23);
            }
        }

        /// <summary>The sun is down.</summary>
        public static bool Night => SkyT.Static<float>("sunIntensity") <= 0.01f;

        /// <summary>The blood moon's horde is coming or is here.</summary>
        public static bool BloodMoon
        {
            get
            {
                var player = PlayerAny();
                if (player != null && PlayerT.Member<bool>("IsBloodMoon").Get(player)) return true;
                int day = Day;
                return day > 0 && SkyT.Static<int>("bloodmoonDay") == day;
            }
        }

        /// <summary>A no-argument float method of the game's, by name (a clock), or 0.</summary>
        static float StaticCall(GameType type, string method)
        {
            var t = type.ClrType;
            if (t == null) return 0f;
            try
            {
                var m = t.GetMethod(method, System.Reflection.BindingFlags.Static
                    | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                var v = m?.Invoke(null, null);
                return v is float f ? f : v is double d ? (float)d : 0f;
            }
            catch
            {
                return 0f;
            }
        }

        /// <summary>How many players are in the world, the local one included.</summary>
        public static int PlayerCount()
        {
            var world = CurrentWorld();
            var players = world == null ? null : PlayersF.Get(world);
            int count = DictionaryCount(players);
            return Mathf.Clamp(count <= 0 ? 1 : count, 1, 64);
        }

        /// <summary>A <c>DictionaryList</c>'s Count: its own property, else its list's.</summary>
        public static int DictionaryCount(object list)
        {
            if (list == null) return 0;
            var t = list.GetType();
            var p = t.GetProperty("Count", System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            try
            {
                if (p != null && p.GetValue(list) is int c) return c;
                var l = t.GetField("list", System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (l != null && l.GetValue(list) is System.Collections.ICollection items) return items.Count;
                if (l != null && l.GetValue(list) is System.Collections.IList row) return row.Count;
            }
            catch
            {
                // A missing count reads as none.
            }
            return 0;
        }

        /// <summary>
        /// Living zombies, animals and bandits within <paramref name="radius"/> of the player, as
        /// (count, nearest distance, nearest kind). Only hostiles and animals: never the players.
        /// </summary>
        public static void Threats(float radius, out int count, out float nearest, out string kind)
        {
            count = 0;
            nearest = 0f;
            kind = "unknown";
            var world = CurrentWorld();
            var player = PlayerAny();
            if (world == null || player == null) return;
            var all = EntityAlivesF.Get(world);
            if (!(all is System.Collections.IList list)) return;
            var here = Position.Get(player);
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || Dead.Get(e) || ReferenceEquals(e, player)) continue;
                string k = KindOf(e);
                if (k == null) continue;
                float d = Vector3.Distance(here, Position.Get(e));
                if (d > radius) continue;
                count++;
                if (nearest <= 0f || d < nearest)
                {
                    nearest = d;
                    kind = k;
                }
            }
        }

        /// <summary>
        /// What kind of living thing a game entity is, by the name of its own type: a zombie, an
        /// animal, a bandit, a vulture, or null for anything that is not a threat (a player, an entity
        /// we cannot name).
        /// </summary>
        static string KindOf(object entity)
        {
            for (var t = entity.GetType(); t != null; t = t.BaseType)
            {
                switch (t.Name)
                {
                    case "EntityPlayer":
                    case "EntityPlayerLocal":
                    case "EntityTrader":
                        return null;
                    case "EntityZombie":
                        return "zombie";
                    case "EntityVulture":
                        return "vulture";
                    case "EntityBandit":
                        return "bandit";
                    case "EntityAnimal":
                        return "animal";
                }
            }
            // A base EntityAlive that is neither a player nor one of the kinds above: not a threat we name.
            return null;
        }

        /// <summary>Her ground mask: the game's own solid layers, from its Constants.</summary>
        public static int GroundMask()
        {
            var layers = new[]
            {
                "cLayerDefault", "cLayerTerrain", "cLayerTerrainCollision", "cLayerPhysics",
                "cLayerItems", "cLayerTrees", "cLayerGrass", "cLayerGlass", "cLayerWires",
                "cLayerLargeEntityBlocker",
            };
            int mask = 0;
            foreach (var name in layers)
            {
                int layer = ConstantsT.Static<int>(name);
                if (layer >= 0 && layer < 32) mask |= 1 << layer;
            }
            // Nothing resolved (a game update renamed them): the foundation's own default.
            return mask == 0 ? Physics.DefaultRaycastLayers : mask;
        }

        /// <summary>Every lookup the game did not answer, for the log: call once after the first frame.</summary>
        public static string Missing() => GameType.Missing.Count == 0 ? "" : string.Join(", ", GameType.Missing);
    }
}
