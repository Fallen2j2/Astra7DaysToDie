using System;
using Astra.Bridge;
using Astra.Sdk;
using UnityEngine;

namespace Astra7DaysToDie
{
    /// <summary>
    /// Astra Link: the tools her AI may call in 7 Days to Die, and what the game tells her (the
    /// context, the events). Everything here is a LOOK or a WORD — no tool touches the game's world —
    /// so nothing is <c>danger = "game"</c>, and she is always said to be not alone, which is what
    /// makes Astra refuse any game tool this integration never declared.
    /// <para>It does nothing at all unless Astra started the game with a link file for this
    /// integration: every call below is a no-op then, so the same code runs either way.</para>
    /// </summary>
    sealed class Link
    {
        readonly GameIntegration astra;
        readonly Companion company;

        // Edges for the events: the last state seen, so each event is sent once, at the change.
        bool wasInWorld;
        int lastHealth = -1;
        bool wasDead;
        bool wasAirborne;
        float fallStartY;

        float nextContext;

        /// <summary>Her feet as of the last frame the foundation drew her (a tool answers with it).</summary>
        public Vector3 HerFeet { get; set; }

        public Link(GameIntegration astra, Companion company)
        {
            this.astra = astra;
            this.company = company;
        }

        /// <summary>Register the tools and the frame handler. Call once, where the integration registers.</summary>
        public void Register()
        {
            astra.Link.Tool("move", args =>
            {
                string to = args.Str("to");
                if (to != "follow" && to != "stay" && to != "come") return LinkResult.Refuse(LinkRefusal.BadArgs);
                if (!AstraSdk.Drawn) return LinkResult.Refuse(LinkRefusal.NotHolding);
                var player = Game.PlayerAny();
                if (player == null) return LinkResult.Refuse(LinkRefusal.NotInWorld);
                if (!Game.PlayerAlive(player)) return LinkResult.Refuse(LinkRefusal.PlayerDead);
                company.Tell(to);
                float distance = Vector3.Distance(HerFeet, Game.Feet(player));
                return LinkResult.Done(new LinkData().Set("doing", to).Set("distance_m", Round(distance)));
            });

            astra.Link.Tool("get_status", _ =>
            {
                var player = Game.PlayerAny();
                if (player == null) return LinkResult.Refuse(LinkRefusal.NotInWorld);
                return LinkResult.Done(Status(player));
            });

            astra.Link.Tool("threats_nearby", args =>
            {
                if (!Game.InWorld) return LinkResult.Refuse(LinkRefusal.NotInWorld);
                float radius = Mathf.Clamp((float)(args.Num("radius_m") ?? 30), 5f, 100f);
                Game.Threats(radius, out int count, out float nearest, out string kind);
                var data = new LinkData().Set("found", count > 0).Set("count", count);
                if (count > 0) data.Set("nearest_m", Round(nearest)).Set("nearest_kind", kind);
                return LinkResult.Done(data);
            });

            astra.Link.OnFrame(Tick);
        }

        /// <summary>Every frame while Link has a connection: quiet, alone, the context, the events.</summary>
        void Tick()
        {
            var link = astra.Link;
            bool inWorld = Game.InWorld;
            var player = Game.PlayerAny();

            // A menu or a loading screen: Astra does not speak on her own there.
            link.Quiet(!inWorld);
            // She is never alone with this integration's tools (they are all look-and-talk): keeping
            // this false is what makes Astra refuse any danger = "game" tool outright.
            link.Alone(false);

            if (inWorld != wasInWorld)
            {
                wasInWorld = inWorld;
                if (inWorld) link.Event("session_started");
                else
                {
                    link.Event("session_ended");
                    lastHealth = -1;
                    wasDead = false;
                    wasAirborne = false;
                }
            }

            if (inWorld && player != null) Edges(link, player);

            if (inWorld && Time.realtimeSinceStartup >= nextContext)
            {
                nextContext = Time.realtimeSinceStartup + 1f;
                link.Context(Context(player));
            }
        }

        /// <summary>The events, each once, at the change: hurt, fell, died, revived.</summary>
        void Edges(GameLink link, object player)
        {
            bool dead = !Game.PlayerAlive(player);
            int health = Game.HealthPercent(player);

            if (dead && !wasDead)
            {
                link.Event("player_died");
                wasDead = true;
            }
            else if (!dead && wasDead)
            {
                link.Event("player_revived");
                wasDead = false;
                lastHealth = health;
            }

            if (!dead && !wasDead)
            {
                if (lastHealth >= 0 && health < lastHealth)
                {
                    int lost = lastHealth - health;
                    // A word for a hit that took a tenth of their health or more, not every scratch.
                    if (lost >= 10)
                        link.Event("player_hurt", new LinkData().Set("damage_pct", lost).Set("health_pct", health));
                }
                lastHealth = health;
            }

            // A fall: airborne, then down again, far enough to matter.
            bool airborne = !Game.OnGroundOf(player);
            if (airborne && !wasAirborne) fallStartY = Game.Feet(player).y;
            else if (!airborne && wasAirborne)
            {
                float drop = fallStartY - Game.Feet(player).y;
                if (drop >= 3f) link.Event("player_fell", new LinkData().Set("height_m", Round(drop)));
            }
            wasAirborne = airborne;
        }

        /// <summary>What the world is like now, under astra/context.json.</summary>
        LinkData Context(object player) =>
            player == null
                ? new LinkData().Set("where", "menu").Set("her_work", "idle").Set("players", 1)
                : Status(player);

        /// <summary>The world's facts, under astra/context.json and get_status.result.json alike.</summary>
        LinkData Status(object player)
        {
            var data = new LinkData()
                .Set("where", "world")
                .Set("her_work", Doing(player))
                .Set("players", Game.PlayerCount())
                .Set("health_pct", Game.HealthPercent(player))
                .Set("stamina_pct", Game.StaminaPercent(player))
                .Set("water_pct", Game.WaterPercent(player))
                .Set("biome", Game.Biome(player))
                .Set("night", Game.Night)
                .Set("blood_moon", Game.BloodMoon)
                .Set("hour", Game.Hour);
            int day = Game.Day;
            if (day > 0) data.Set("day", day);
            return data;
        }

        string Doing(object player) =>
            company.Doing(player == null ? 0f : Vector3.Distance(HerFeet, Game.Feet(player)));

        static double Round(float v) => Math.Round(v, 1);
    }
}
