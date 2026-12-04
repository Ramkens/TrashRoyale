using System.Collections.Generic;
using UnityEngine;
using TrashRoyale.Combat;

namespace TrashRoyale.Match
{
    public static class ArenaBuilder
    {
        /// <param name="arenaIndex">Which arena to show; -1 picks by the player's trophies.</param>
        public static void Build(MatchManager match, ArenaController arena, int arenaIndex = -1)
        {
            if (arenaIndex < 0)
                arenaIndex = ArenaTheme.IndexFor(TrashRoyale.Persistence.PlayerProfile.Load().trophies);

            ArenaScenery.Build(arenaIndex);
            BuildTowers(match);
            ConfigureCamera();
            ConfigureLight();
        }

        static void BuildTowers(MatchManager match)
        {
            match.PlayerSideTowers.Clear();
            match.EnemySideTowers.Clear();
            for (int side = -1; side <= 1; side += 2)
            {
                var pTower = MakeTower($"PlayerTower_{(side == -1 ? "L" : "R")}", new Vector3(side * 2.8f, 0f, -ArenaController.HalfLength + 1.2f), Team.Player, false);
                var eTower = MakeTower($"EnemyTower_{(side == -1 ? "L" : "R")}", new Vector3(side * 2.8f, 0f, ArenaController.HalfLength - 1.2f), Team.Enemy, false);
                match.PlayerSideTowers.Add(pTower);
                match.EnemySideTowers.Add(eTower);
            }
            match.PlayerKing = MakeTower("PlayerKing", new Vector3(0f, 0f, -ArenaController.HalfLength + 0.4f), Team.Player, true);
            match.EnemyKing = MakeTower("EnemyKing", new Vector3(0f, 0f, ArenaController.HalfLength - 0.4f), Team.Enemy, true);
        }

        static Tower MakeTower(string name, Vector3 pos, Team team, bool king)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            ArenaScenery.BuildTowerModel(go.transform, team, king);

            var aim = new GameObject("Aim");
            aim.transform.SetParent(go.transform, false);
            aim.transform.localPosition = new Vector3(0, king ? 1.6f : 1.2f, 0);

            var tower = go.AddComponent<Tower>();
            tower.aimPoint = aim.transform;
            tower.InitTower(team, king);
            return tower;
        }

        static void ConfigureCamera()
        {
            var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>() ?? camGo.AddComponent<Camera>();
            // High Clash Royale-style 3/4 angle: nearly top-down with a slight
            // pitch back so the arena fills the screen. Both halves visible.
            cam.transform.position = new Vector3(0f, 22f, -13.2f);
            cam.transform.rotation = Quaternion.Euler(64f, 0f, 0f);
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 60f;
            cam.backgroundColor = ArenaScenery.Look.Outside;
            cam.clearFlags = CameraClearFlags.SolidColor;
            if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
        }

        static void ConfigureLight()
        {
            var look = ArenaScenery.Look;
            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            light.color = look.Sun;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.55f;
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = look.Ambient * 0.9f;
            RenderSettings.fog = false;
        }
    }
}
