using System;
using BepInEx.Configuration;
using Jundroo.Common.Math;
using UnityEngine;

namespace SP2Minimap
{
    public partial class MinimapGui : MonoBehaviour
    {
        private const float KnotToMps = Plugin.KnotToMps;
        private const float FeetToMeters = 0.3048f;
        private const float FpmToMps = 0.00508f;

        private int _consoleTab;          // 0 AP, 1 ATC, 2 WPT, 3 KEYS
        private int _wptRouteIndex;
        private string _wptRouteStatus = "";
        private int _knobActive = -1;
        private float _knobLastY;
        private bool _miniResizing;
        private Vector2 _miniResizeStart;
        private float _miniStartSize;
        private bool _consoleResizing;
        private Vector2 _consoleResizeStart;
        private float _consoleStartW;
        private float _consoleStartH;
        private float _consoleScroll;
        private Vector2 _knobGroupOrigin;
        private static Texture2D _knobBg;
        private static Texture2D _knobTick;

        // ───────────────────────── 主面板 ─────────────────────────
        private void DrawPanel()
        {
            InitMcp();
            Plugin.SettingsOpen = false;
            Plugin.NoteOpen = false;
            _noteOpen = false;

            MinimapRenderer r = Plugin.Renderer;
            bool fs = Plugin.IsFullscreen;
            float cw = fs ? Plugin.CfgConsoleFullW.Value : Plugin.CfgConsoleW.Value;
            float ch = fs ? Plugin.CfgConsoleFullH.Value : Plugin.CfgConsoleH.Value;
            float cx = fs ? Plugin.CfgConsoleFullX.Value : Plugin.CfgPanelX.Value;
            float cy = fs ? Plugin.CfgConsoleFullY.Value : Plugin.CfgPanelY.Value;
            float w = Mathf.Clamp(cw, 440f, (float)Screen.width - 40f);
            float h = Mathf.Clamp(ch, 240f, (float)Screen.height - 40f);
            float x = cx < 0f ? (float)Screen.width - w - 20f : cx;
            float y = cy < 0f ? 20f : cy;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, (float)Screen.width - w));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, (float)Screen.height - h));
            _panelRect = new Rect(x, y, w, h);

            FillRect(_panelRect, new Color(0.045f, 0.06f, 0.07f, 0.98f));
            DrawBezelFrame(_panelRect, false);
            FillRect(new Rect(x + 2f, y + 2f, w - 4f, 22f), new Color(0.13f, 0.145f, 0.155f, 1f));
            FillRect(new Rect(x + 2f, y + 23f, w - 4f, 1f), ColAmber);
            FillRect(new Rect(x, y, 3f, 24f), ColAmber);
            GUI.Label(new Rect(x + 10f, y, w - 150f, 24f), "SKAVIIND  FLIGHT CONSOLE", _mcpTitle);

            if (FlatButton(new Rect(x + w - 24f, y + 3f, 18f, 18f), "x", false))
            {
                Plugin.BlockGameInputUntil = Time.unscaledTime + 0.5f;
                Plugin.GuiVisible = false;
                return;
            }
            if (FlatButton(new Rect(x + w - 70f, y + 3f, 42f, 18f), "FULL", Plugin.IsFullscreen))
                Plugin.ToggleFullscreen();
            if (FlatButton(new Rect(x + w - 116f, y + 3f, 42f, 18f), "MAP", Plugin.MinimapVisible))
            {
                Plugin.MinimapVisible = !Plugin.MinimapVisible;
                if ((object)Plugin.Renderer != null) Plugin.Renderer.SetVisible(Plugin.MinimapVisible);
            }

            float tx = x + 10f;
            float ty = y + 30f;
            DrawConsoleTab(ref tx, ty, 0, "AP");
            DrawConsoleTab(ref tx, ty, 1, "ATC");
            DrawConsoleTab(ref tx, ty, 2, "WPT");
            DrawConsoleTab(ref tx, ty, 3, "KEYS");

            HandlePanelDrag(new Rect(x, y, w - 140f, 24f));
            Rect grip = new Rect(x + w - 22f, y + h - 22f, 20f, 20f);
            HandleConsoleResize(grip);
            DrawGrip(grip);

            Rect body = new Rect(x + 10f, y + 62f, w - 20f, h - 92f);
            if (_consoleTab == 2)
            {
                DrawWptTab(body, r);
            }
            else
            {
                // 面板高度很小时，用滚轮滚动查看剩余内容（旋钮不再吃滚轮）。
                float contentH = (_consoleTab == 0) ? 900f : ((_consoleTab == 1) ? 420f : 320f);
                float maxScroll = Mathf.Max(0f, contentH - body.height);
                Event wheel = Event.current;
                if (wheel != null && wheel.type == EventType.ScrollWheel && body.Contains(wheel.mousePosition))
                {
                    _consoleScroll = Mathf.Clamp(_consoleScroll + wheel.delta.y * 30f, 0f, maxScroll);
                    wheel.Use();
                }
                _consoleScroll = Mathf.Clamp(_consoleScroll, 0f, maxScroll);
                GUI.BeginGroup(body);
                _knobGroupOrigin = new Vector2(body.x, body.y);
                Rect content = new Rect(0f, 0f - _consoleScroll, body.width, contentH);
                switch (_consoleTab)
                {
                    case 0: DrawApTab(content, r); break;
                    case 1: DrawAtcTab(content, r); break;
                    default: DrawKeysTab(content); break;
                }
                _knobGroupOrigin = Vector2.zero;
                GUI.EndGroup();
                _knobGroupOrigin = Vector2.zero;
                if (maxScroll > 0f)
                {
                    float trackH = body.height - 8f;
                    float barH = Mathf.Max(18f, trackH * (body.height / contentH));
                    float barY = body.y + 4f + (trackH - barH) * (_consoleScroll / maxScroll);
                    FillRect(new Rect(body.xMax - 4f, barY, 3f, barH), new Color(0.7f, 0.75f, 0.8f, 0.7f));
                }
            }
        }

        private void DrawConsoleTab(ref float x, float y, int id, string label)
        {
            if (FlatButton(new Rect(x, y, 80f, 24f), label, _consoleTab == id))
                _consoleTab = id;
            x += 84f;
        }

        // ───────────────────────── AP ─────────────────────────
        private void DrawApTab(Rect body, MinimapRenderer r)
        {
            float y = body.y;

            Rect status = new Rect(body.x, y, body.width, 58f);
            DrawInset(status);
            string apState = Plugin.NavEnabled ? "AP ENGAGED" : "AP STANDBY";
            GUI.Label(new Rect(status.x + 8f, status.y + 3f, status.width - 130f, 16f),
                apState + "   MODE " + Plugin.ArmedModeSummary + (Plugin.ArmedLnav ? "  RTE CURVE" : "") + (Plugin.ActiveCraftName.Length > 0 ? "   CRAFT " + Plugin.ActiveCraftName : ""), _mcpStatus);
            if (r != null)
            {
                string cur = "CUR  HDG " + r.DebugCurrentHD.ToString("F0") +
                             "  ALT " + (r.DebugCurrentAlt / FeetToMeters).ToString("F0") +
                             "  IAS " + (r.DebugCurrentIAS / KnotToMps).ToString("F0");
                string tgt = "AUTO HDG " + Plugin.AutoTargetHD.ToString("F0") +
                             "  ALT " + (Plugin.AutoTargetAlt / FeetToMeters).ToString("F0") +
                             "  IAS " + (Plugin.AutoTargetIAS / KnotToMps).ToString("F0");
                string xte = "XTE " + Plugin.AutoCrossTrack.ToString("F0") + " m";
                GUI.Label(new Rect(status.x + 8f, status.y + 20f, status.width - 130f, 15f), cur, _mcpHint);
                GUI.Label(new Rect(status.x + 8f, status.y + 34f, status.width - 130f, 15f), tgt + "   " + xte, _mcpHint);
            }
            if (FlatButton(new Rect(status.xMax - 116f, status.y + 17f, 108f, 24f),
                Plugin.NavEnabled ? "DISENGAGE" : "ENGAGE", Plugin.NavEnabled))
                Plugin.ToggleAutopilot();
            y += 64f;

            DrawSectionHeader(body, ref y, "PRIMARY TARGETS");
            float pw = (body.width - 18f) / 4f;
            DrawKnob(new Rect(body.x, y, pw, 100f), 1, "HDG", "deg",
                Plugin.CfgFixedHD.Value, 0f, 360f, 1f, true,
                delegate (float v) { Plugin.CfgFixedHD.Value = v; Plugin.CfgHdMode.Value = "FIXED"; Plugin.ArmedHdg = true; Plugin.ArmedLnav = false; },
                delegate (float v) { return v.ToString("F0"); },
                null);
            DrawKnob(new Rect(body.x + (pw + 6f), y, pw, 100f), 2, "ALT", "ft",
                Plugin.CfgFixedAlt.Value / FeetToMeters, 0f, 90000f, 100f, false,
                delegate (float v) { Plugin.CfgFixedAlt.Value = v * FeetToMeters; Plugin.CfgAltMode.Value = "FIXED"; Plugin.ArmedAlt = true; Plugin.ArmedVs = false; Plugin.ArmedVnav = false; Plugin.SyncControlOverrides(); },
                delegate (float v) { return v.ToString("F0"); },
                delegate (float v) { return GameAltitude(v * FeetToMeters); });
            DrawKnob(new Rect(body.x + (pw + 6f) * 2f, y, pw, 100f), 3, "IAS", "kt",
                Plugin.CfgFixedIAS.Value / KnotToMps, 0f, 1000f, 1f, false,
                delegate (float v) { Plugin.CfgFixedIAS.Value = v * KnotToMps; Plugin.CfgIasMode.Value = "FIXED"; Plugin.ArmedSpdNav = false; Plugin.ArmedSpd = true; },
                delegate (float v) { return v.ToString("F0"); },
                delegate (float v) { return GameSpeed(v * KnotToMps); });
            DrawKnob(new Rect(body.x + (pw + 6f) * 3f, y, pw, 100f), 4, "VS", "fpm",
                Plugin.CfgFixedVS.Value, -6000f, 6000f, 100f, false,
                delegate (float v) { Plugin.CfgFixedVS.Value = v; Plugin.ApVsTarget = float.NaN; Plugin.ArmedVs = true; Plugin.ArmedAlt = false; Plugin.SyncControlOverrides(); },
                delegate (float v) { return v.ToString("F0"); },
                delegate (float v) { return GameVerticalSpeedUnit(v * FpmToMps); });
            y += 104f;

            DrawSectionHeader(body, ref y, "MODES");
            float mw = (body.width - 8f * 3f) / 9f;
            int mi = 0;
            ModeButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "HDG", ref Plugin.ArmedHdg);
            bool altWas = Plugin.ArmedAlt;
            ModeButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "ALT", ref Plugin.ArmedAlt);
            if (!altWas && Plugin.ArmedAlt) Plugin.ArmedVs = false;
            ModeButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "IAS", ref Plugin.ArmedSpd);
            ModeButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "SPDNAV", ref Plugin.ArmedSpdNav);
            bool vsWas = Plugin.ArmedVs;
            ModeButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "VS", ref Plugin.ArmedVs);
            if (!vsWas && Plugin.ArmedVs) Plugin.ArmedAlt = false;
            ModeButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "LNAV", ref Plugin.ArmedLnav);
            if (FlatButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "VNAV", Plugin.ArmedVnav))
            {
                Plugin.ArmedVnav = !Plugin.ArmedVnav;
                if (Plugin.ArmedVnav)
                {
                    Plugin.ArmedVs = false;
                    Plugin.VsCaptured = false;
                }
                Plugin.SyncControlOverrides();
            }
            if (FlatButton(new Rect(body.x + mi++ * (mw + 3f), y, mw, 24f), "APP", Plugin.ApprArmed))
            {
                Plugin.ApprArmed = !Plugin.ApprArmed;
                if (Plugin.ApprArmed)
                {
                    Plugin.ArmedLnav = true;
                    Plugin.ArmedVnav = true;
                    Plugin.ArmedHdg = true;
                    Plugin.ArmedAlt = true;
                    Plugin.ArmedSpdNav = true;
                    Plugin.ArmedVs = false;
                    Plugin.VsCaptured = false;
                }
            }
            if (FlatButton(new Rect(body.x + mi * (mw + 3f), y, mw, 24f), "E6B", _e6b.Open))
                _e6b.Open = !_e6b.Open;
            y += 28f;

            DrawSectionHeader(body, ref y, "GAINS");
            float sw = (body.width - 12f) / 3f;
            DrawKnob(new Rect(body.x, y, sw, 70f), 5, "MACH", "",
                Plugin.MachTarget, 0.1f, 0.92f, 0.01f, false,
                delegate (float v) { Plugin.SetMachTarget(v); },
                delegate (float v) { return v.ToString("F2"); }, null);
            DrawKnob(new Rect(body.x + sw + 6f, y, sw, 70f), 6, "MAX BANK", "deg",
                Plugin.CfgApMaxBank.Value, 5f, 60f, 1f, false,
                delegate (float v) { Plugin.CfgApMaxBank.Value = v; },
                delegate (float v) { return v.ToString("F0"); }, null);
            DrawKnob(new Rect(body.x + (sw + 6f) * 2f, y, sw, 70f), 7, "HDG>BANK", "",
                Plugin.CfgApHdgToBank.Value, 0.5f, 10f, 0.1f, false,
                delegate (float v) { Plugin.CfgApHdgToBank.Value = v; },
                delegate (float v) { return v.ToString("F1"); }, null);
            y += 74f;
            DrawKnob(new Rect(body.x, y, sw, 70f), 8, "ALT>PITCH", "",
                Plugin.CfgApAltToPitch.Value, 0.05f, 1.5f, 0.01f, false,
                delegate (float v) { Plugin.CfgApAltToPitch.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            DrawKnob(new Rect(body.x + sw + 6f, y, sw, 70f), 9, "VS DAMP", "",
                Plugin.CfgApVsDamp.Value, 0f, 5f, 0.05f, false,
                delegate (float v) { Plugin.CfgApVsDamp.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            DrawKnob(new Rect(body.x + (sw + 6f) * 2f, y, sw, 70f), 10, "RESP", "",
                Plugin.CfgApRespGain.Value, 0.1f, 4f, 0.05f, false,
                delegate (float v) { Plugin.CfgApRespGain.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            y += 74f;

            DrawSectionHeader(body, ref y, "FINE");
            DrawKnob(new Rect(body.x, y, sw, 70f), 11, "PITCH GAIN", "",
                Plugin.CfgApPitchScale.Value, 0.2f, 3f, 0.05f, false,
                delegate (float v) { Plugin.CfgApPitchScale.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            DrawKnob(new Rect(body.x + sw + 6f, y, sw, 70f), 12, "ROLL GAIN", "",
                Plugin.CfgApRollScale.Value, 0.2f, 3f, 0.05f, false,
                delegate (float v) { Plugin.CfgApRollScale.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            DrawKnob(new Rect(body.x + (sw + 6f) * 2f, y, sw, 70f), 14, "VS GAIN", "",
                Plugin.CfgApVsGain.Value, 0.1f, 10f, 0.05f, false,
                delegate (float v) { Plugin.CfgApVsGain.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            y += 74f;

            DrawSectionHeader(body, ref y, "TREND");
            DrawKnob(new Rect(body.x, y, sw, 70f), 15, "RTE TREND", "",
                Plugin.CfgApRouteTrendGain.Value, 0f, 3f, 0.05f, false,
                delegate (float v) { Plugin.CfgApRouteTrendGain.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            DrawKnob(new Rect(body.x + sw + 6f, y, sw, 70f), 16, "ALT TREND", "",
                Plugin.CfgApAltTrendGain.Value, 0f, 2f, 0.05f, false,
                delegate (float v) { Plugin.CfgApAltTrendGain.Value = v; },
                delegate (float v) { return v.ToString("F2"); }, null);
            DrawKnob(new Rect(body.x + (sw + 6f) * 2f, y, sw, 70f), 17, "RTE LEAD", "s",
                Plugin.CfgApRouteLeadSec.Value, 2f, 20f, 0.5f, false,
                delegate (float v) { Plugin.CfgApRouteLeadSec.Value = v; },
                delegate (float v) { return v.ToString("F1"); }, null);
            y += 74f;

            DrawSectionHeader(body, ref y, "OPTIONS");
            float tw = (body.width - 8f) * 0.5f;
            if (FlatButton(new Rect(body.x, y, tw, 24f), "LOW MANEUVER", Plugin.CfgApLowManeuver.Value))
                Plugin.CfgApLowManeuver.Value = !Plugin.CfgApLowManeuver.Value;
            if (FlatButton(new Rect(body.x + tw + 8f, y, tw, 24f), "YAW COUPLING", Plugin.HdgYawCoupling))
            {
                Plugin.HdgYawCoupling = !Plugin.HdgYawCoupling;
                Plugin.SyncControlOverrides();
            }
            y += 28f;

            DrawSectionHeader(body, ref y, "APPROACH");
            Rect app = new Rect(body.x, y, body.width, 30f);
            DrawInset(app);
            GUI.Label(new Rect(app.x + 8f, app.y + 6f, app.width - 16f, 18f),
                "APP " + (Plugin.ApprArmed ? "ARMED" : "OFF") +
                "    RWY " + (string.IsNullOrEmpty(Plugin.ApprRunway) ? "--" : Plugin.ApprRunway) +
                "    AIRPORT " + (string.IsNullOrEmpty(Plugin.ApprAirport) ? "--" : Plugin.ApprAirport) +
                "    GS 3.0", _mcpStatus);
            y += 36f;
            DrawKnob(new Rect(body.x, y, sw, 100f), 13, "LANDING IAS", "kt",
                Plugin.CfgLandingIas.Value / KnotToMps, 10f, 400f, 1f, false,
                delegate (float v) { Plugin.CfgLandingIas.Value = v * KnotToMps; },
                delegate (float v) { return v.ToString("F0"); },
                delegate (float v) { return (v * KnotToMps).ToString("F0") + " m/s"; });
        }

        private void DrawSectionHeader(Rect body, ref float y, string title)
        {
            Rect r = new Rect(body.x, y, body.width, 18f);
            FillRect(r, new Color(0.10f, 0.11f, 0.115f, 1f));
            FillRect(new Rect(r.x, r.y, 3f, r.height), ColAmber);
            GUIStyle st = new GUIStyle(_mcpTitle);
            st.fontSize = 12;
            st.alignment = TextAnchor.MiddleLeft;
            st.clipping = TextClipping.Overflow;
            GUI.Label(new Rect(r.x + 8f, r.y, r.width - 8f, r.height), title, st);
            y += 21f;
        }
        private void ModeButton(Rect rect, string label, ref bool value)
        {
            if (FlatButton(rect, label, value))
            {
                value = !value;
                Plugin.SyncControlOverrides();
            }
        }

        // ───────────────────────── ATC ─────────────────────────
        private void DrawAtcTab(Rect body, MinimapRenderer r)
        {
            float y = body.y;
            if (FlatButton(new Rect(body.x, y, 180f, 24f), "TCAS / ATC OVERLAY", Plugin.ShowTcas))
                Plugin.ShowTcas = !Plugin.ShowTcas;
            y += 32f;

            GUI.Label(new Rect(body.x, y, body.width, 20f),
                "BRIDGE: " + (Plugin.ClientHudOwned ? "CLIENT ATTACHED" : "LISTENING / IDLE"), _mcpStatus);
            y += 24f;
            GUI.Label(new Rect(body.x, y, body.width, 20f),
                "PLAYERS " + (r != null ? r.PlayerEntries.Count : 0) +
                "    AI " + (r != null ? r.AiEntries.Count : 0) +
                "    SPAWNS " + (r != null ? r.SpawnEntries.Count : 0) +
                "    AIRPORTS " + (r != null ? r.AirportEntries.Count : 0), _mcpStatus);
            y += 30f;

            FillRect(new Rect(body.x, y, body.width, 18f), ColPanelBg);
            GUI.Label(new Rect(body.x + 8f, y, body.width - 8f, 18f), "TRAFFIC", _mcpTitle);
            y += 22f;
            if (r != null)
            {
                DrawAtcEntryList(r.PlayerEntries, "PLAYER", y, body.x, body.width);
                y += Mathf.Min(r.PlayerEntries.Count, 6) * 20f + 6f;
                DrawAtcEntryList(r.AiEntries, "AI", y, body.x, body.width);
            }
        }

        private void DrawAtcEntryList(System.Collections.Generic.List<MinimapEntry> list, string tag, float y, float x, float width)
        {
            if (list == null) return;
            int n = Mathf.Min(list.Count, 6);
            for (int i = 0; i < n; i++)
            {
                MinimapEntry e = list[i];
                if (e == null) continue;
                GUI.Label(new Rect(x + 4f, y + i * 20f, width - 8f, 18f),
                    tag + "  " + (string.IsNullOrEmpty(e.Label) ? "?" : e.Label), _mcpStatus);
            }
        }

        // ───────────────────────── WPT ─────────────────────────
        private void DrawWptTab(Rect body, MinimapRenderer r)
        {
            if (r == null) return;
            GUILayout.BeginArea(body);
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            if (BtnW("ADD AHEAD", 92f, false, 24f)) r.AddWaypointAhead(500f);
            if (BtnW("CLEAR", 64f, false, 24f)) r.ClearWaypoints();
            if (BtnW(Plugin.CfgShowWaypoints.Value ? "SHOW ON" : "SHOW OFF", 88f, Plugin.CfgShowWaypoints.Value, 24f))
                Plugin.CfgShowWaypoints.Value = !Plugin.CfgShowWaypoints.Value;
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.Label("CURVE + XTE", _mcpStatus, new GUILayoutOption[1] { GUILayout.Width(150f) });
            GUILayout.Label("ARC + FLY-BY   PASS " + Plugin.CfgPassRadius.Value.ToString("F0") + " m", _mcpHint);
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            DrawWptRouteLoader();
            GUILayout.Space(4f);
            _scroll = GUILayout.BeginScrollView(_scroll, Array.Empty<GUILayoutOption>());
            DrawWaypointListContent(r);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawWptRouteLoader()
        {
            NavGroupData group = NavDataStore.Active;
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            if (BtnW("<", 28f, false, 22f))
            {
                NavDataStore.ActiveIndex = (NavDataStore.ActiveIndex + NavDataStore.Groups.Count - 1) % NavDataStore.Groups.Count;
                _wptRouteIndex = 0;
                group = NavDataStore.Active;
            }
            GUILayout.Label("GRP " + group.name, _mcpStatus, new GUILayoutOption[1] { GUILayout.Width(140f) });
            if (BtnW(">", 28f, false, 22f))
            {
                NavDataStore.ActiveIndex = (NavDataStore.ActiveIndex + 1) % NavDataStore.Groups.Count;
                _wptRouteIndex = 0;
                group = NavDataStore.Active;
            }
            GUILayout.Label("LOAD ROUTE", _mcpHint);
            GUILayout.EndHorizontal();
            int count = ((group.routes != null) ? group.routes.Count : 0);
            if (count == 0)
            {
                GUILayout.Label("no saved routes - save in DATA > ROUTES", _mcpHint);
                return;
            }
            _wptRouteIndex = Mathf.Clamp(_wptRouteIndex, 0, count - 1);
            SavedRouteData route = group.routes[_wptRouteIndex];
            if (route == null)
            {
                return;
            }
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            if (BtnW("<", 28f, false, 22f))
            {
                _wptRouteIndex = (_wptRouteIndex + count - 1) % count;
            }
            GUILayout.Label(route.name + " (" + route.waypoints.Count + ")", _mcpStatus, new GUILayoutOption[1] { GUILayout.Width(150f) });
            if (BtnW(">", 28f, false, 22f))
            {
                _wptRouteIndex = (_wptRouteIndex + 1) % count;
            }
            if (BtnW("LOAD", 54f, false, 22f))
            {
                LoadRoute(route);
                _wptRouteStatus = "loaded " + route.name;
                Plugin.Log.LogInfo((object)("[NAV] loaded route from WPT tab: " + route.name));
            }
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(_wptRouteStatus))
            {
                GUILayout.Label(_wptRouteStatus, _mcpHint);
            }
        }

        // ───────────────────────── KEYS ─────────────────────────
        private void DrawKeysTab(Rect body)
        {
            float y = body.y;
            SettingRow(ref y, body, "MODIFIER", Plugin.CfgKeyModifier);
            SettingRow(ref y, body, "FULLSCREEN", Plugin.CfgKeyFullscreen);
            SettingRow(ref y, body, "MINIMAP", Plugin.CfgKeyToggle);
            SettingRow(ref y, body, "PANEL", Plugin.CfgKeyGui);
            SettingRow(ref y, body, "ADD WAYPOINT", Plugin.CfgKeyAddWaypointAtCenter);
            SettingRow(ref y, body, "AUTOPILOT", Plugin.CfgKeyToggleNav);

            GUI.Label(new Rect(body.x + 4f, body.yMax - 30f, body.width - 120f, 20f),
                _rebindEntry == null ? "Click REBIND, then press a key." : "PRESS A KEY (Esc cancels)", _mcpStatus);
            if (FlatButton(new Rect(body.xMax - 112f, body.yMax - 32f, 108f, 20f), "RESET KEYS", false))
            {
                Plugin.ResetHotkeys();
                _rebindEntry = null;
            }
            HandleHotkeyRebind();
        }

        private void HandleHotkeyRebind()
        {
            if (_rebindEntry == null) return;
            Event e = Event.current;
            if (e == null) return;

            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Escape ||
                    (_rebindEntry == Plugin.CfgKeyModifier && e.keyCode != KeyCode.None && !Plugin.IsModifierKey(e.keyCode)))
                {
                    _rebindEntry = null;
                }
                else
                {
                    _rebindEntry.Value = e.keyCode;
                    Plugin.SaveHotkeys();
                    _rebindEntry = null;
                }
                e.Use();
            }
            else if (e.type == EventType.MouseDown && Time.frameCount > _rebindStartFrame)
            {
                KeyCode k = KeyCode.None;
                switch (e.button)
                {
                    case 0: k = KeyCode.Mouse0; break;
                    case 1: k = KeyCode.Mouse1; break;
                    case 2: k = KeyCode.Mouse2; break;
                    case 3: k = KeyCode.Mouse3; break;
                    case 4: k = KeyCode.Mouse4; break;
                    case 5: k = KeyCode.Mouse5; break;
                    case 6: k = KeyCode.Mouse6; break;
                }
                if (k != KeyCode.None && !(_rebindEntry == Plugin.CfgKeyModifier && !Plugin.IsModifierKey(k)))
                {
                    _rebindEntry.Value = k;
                    Plugin.SaveHotkeys();
                    _rebindEntry = null;
                    e.Use();
                }
            }
        }

        // ───────────────────────── 旋钮 ─────────────────────────
        /// <summary>
        /// 鼠标在窗口外松开时 OnGUI 可能收不到 MouseUp，这里兜底释放旋钮并保存。
        /// </summary>
        private void ReleaseStuckKnob()
        {
            if (_knobActive >= 0 && !Input.GetMouseButton(0))
            {
                _knobActive = -1;
                GUIUtility.hotControl = 0;
                Plugin.SaveActiveCraftPreset();
                Plugin.Cfg.Save();
            }
        }

        private void DrawKnob(Rect rect, int id, string label, string unit,
            float value, float min, float max, float step, bool wrap,
            Action<float> apply, Func<float, string> fmt, Func<float, string> bezel)
        {
            GUI.Label(new Rect(rect.x, rect.y, rect.width, 16f), string.IsNullOrEmpty(unit) ? label : (label + " " + unit), _mcpLabel);

            float size = Mathf.Min(84f, Mathf.Min(rect.width - 2f, rect.height - 8f));
            Rect circle = new Rect(rect.x + (rect.width - size) * 0.5f, rect.y + 17f, size, size);
            GUI.DrawTexture(circle, KnobTexture());

            float shown = Snap(value, step, min, max, wrap);
            float t = Mathf.InverseLerp(min, max, shown);
            float ang = Mathf.Lerp(135f, -135f, t) * Mathf.Deg2Rad;
            Vector2 c = new Vector2(circle.center.x, circle.center.y);
            Vector2 dir = new Vector2(Mathf.Cos(ang), -Mathf.Sin(ang));
            Vector2 tick = c + dir * (size * 0.5f - 8f);
            GUI.DrawTexture(new Rect(tick.x - 2f, tick.y - 2f, 4f, 4f), KnobTick());
            for (int ti = 0; ti < 11; ti++)
            {
                float ta = Mathf.Lerp(135f, -135f, ti / 10f) * Mathf.Deg2Rad;
                Vector2 tp = c + new Vector2(Mathf.Cos(ta), -Mathf.Sin(ta)) * (size * 0.5f - 3f);
                FillRect(new Rect(tp.x - 1f, tp.y - 1f, 2f, 2f), new Color(0.42f, 0.43f, 0.40f, 0.75f));
            }

            GUIStyle center = new GUIStyle(_mcpDisplay);
            center.alignment = TextAnchor.MiddleCenter;
            center.fontSize = size < 50f ? 12 : 15;
            GUI.Label(circle, fmt != null ? fmt(shown) : shown.ToString("F0"), center);
            if (bezel != null)
                GUI.Label(new Rect(circle.x + 2f, circle.yMax - 28f, circle.width - 4f, 12f), bezel(shown), _mcpHintC);

            Event e = Event.current;
            if (e == null) return;
            Vector2 mouse = e.mousePosition;
            // GUI.BeginGroup 内部事件坐标在不同 Unity 版本下可能是组内坐标或屏幕坐标，
            // 两种都试一次，保证旋钮在滚动组里也能按下拖动。
            if (!rect.Contains(mouse) && _knobGroupOrigin != Vector2.zero)
            {
                Vector2 alt = e.mousePosition - _knobGroupOrigin;
                if (rect.Contains(alt))
                {
                    mouse = alt;
                }
            }

            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(mouse))
            {
                _knobActive = id;
                _knobLastY = mouse.y;
                GUIUtility.hotControl = KnobHot(id);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _knobActive == id)
            {
                float dy = e.delta.y;
                if (Mathf.Abs(dy) > 0.001f)
                {
                    float speed = Mathf.Abs(dy) / Mathf.Max(0.001f, Time.unscaledDeltaTime);
                    float mult = Mathf.Clamp(1f + speed / 2500f * 9f, 1f, 10f);
                    float baseRate = 0.1f * (max - min) / Mathf.Max(1f, (float)Screen.height);
                    float v = value + dy * baseRate * mult;
                    if (wrap)
                    {
                        v %= 360f;
                        if (v < 0f) v += 360f;
                    }
                    else v = Mathf.Clamp(v, min, max);
                    if (!Mathf.Approximately(v, value)) apply(v);
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && _knobActive == id)
            {
                float snapped = Snap(value, step, min, max, wrap);
                if (!Mathf.Approximately(snapped, value)) apply(snapped);
                _knobActive = -1;
                Plugin.SaveActiveCraftPreset();
                Plugin.Cfg.Save();
                if (GUIUtility.hotControl == KnobHot(id)) GUIUtility.hotControl = 0;
                e.Use();
            }
        }

        private static int KnobHot(int id)
        {
            return unchecked((int)0x5A000000) + id;
        }

        private static float Snap(float v, float step, float min, float max, bool wrap)
        {
            if (step > 0.00001f) v = Mathf.Round(v / step) * step;
            if (wrap)
            {
                v %= 360f;
                if (v < 0f) v += 360f;
            }
            else v = Mathf.Clamp(v, min, max);
            return v;
        }

        private static Texture2D KnobTexture()
        {
            if (_knobBg != null) return _knobBg;
            const int s = 64;
            Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float c = s * 0.5f;
            for (int py = 0; py < s; py++)
                for (int px = 0; px < s; px++)
                {
                    float d = Mathf.Sqrt((px + 0.5f - c) * (px + 0.5f - c) + (py + 0.5f - c) * (py + 0.5f - c));
                    if (d > c - 1f) t.SetPixel(px, py, Color.clear);
                    else if (d > c - 6f) t.SetPixel(px, py, new Color(0.18f, 0.72f, 0.42f, 0.95f));
                    else t.SetPixel(px, py, new Color(0.045f, 0.075f, 0.085f, 0.98f));
                }
            t.Apply();
            _knobBg = t;
            return t;
        }

        private static Texture2D KnobTick()
        {
            if (_knobTick != null) return _knobTick;
            _knobTick = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _knobTick.SetPixel(0, 0, new Color(1f, 0.78f, 0.25f, 1f));
            _knobTick.Apply();
            return _knobTick;
        }

        // ───────────────────────── 拟物化外框 ─────────────────────────
        private bool HandleMiniResize()
        {
            Event e = Event.current;
            if (e == null) return false;
            Rect grip = new Rect(_rect.xMax - 20f, _rect.yMax - 20f, 20f, 20f);
            if (e.type == EventType.MouseDown && e.button == 0 && grip.Contains(e.mousePosition))
            {
                _miniResizing = true;
                _miniResizeStart = e.mousePosition;
                _miniStartSize = Plugin.CfgSizePx.Value;
                e.Use();
                return true;
            }
            if (e.type == EventType.MouseDrag && _miniResizing)
            {
                Vector2 d = e.mousePosition - _miniResizeStart;
                Plugin.CfgSizePx.Value = Mathf.Clamp(_miniStartSize + Mathf.Max(d.x, d.y), 120f, 1024f);
                e.Use();
                return true;
            }
            if (e.type == EventType.MouseUp && _miniResizing)
            {
                _miniResizing = false;
                e.Use();
                return true;
            }
            return _miniResizing;
        }

        private bool HandleConsoleResize(Rect grip)
        {
            Event e = Event.current;
            if (e == null) return false;
            bool fs = Plugin.IsFullscreen;
            if (e.type == EventType.MouseDown && e.button == 0 && grip.Contains(e.mousePosition))
            {
                _consoleResizing = true;
                _consoleResizeStart = e.mousePosition;
                _consoleStartW = fs ? Plugin.CfgConsoleFullW.Value : Plugin.CfgConsoleW.Value;
                _consoleStartH = fs ? Plugin.CfgConsoleFullH.Value : Plugin.CfgConsoleH.Value;
                e.Use();
                return true;
            }
            if (e.type == EventType.MouseDrag && _consoleResizing)
            {
                Vector2 d = e.mousePosition - _consoleResizeStart;
                float nw = Mathf.Clamp(_consoleStartW + d.x, 440f, (float)Screen.width - 40f);
                float nh = Mathf.Clamp(_consoleStartH + d.y, 240f, (float)Screen.height - 40f);
                if (fs)
                {
                    Plugin.CfgConsoleFullW.Value = nw;
                    Plugin.CfgConsoleFullH.Value = nh;
                }
                else
                {
                    Plugin.CfgConsoleW.Value = nw;
                    Plugin.CfgConsoleH.Value = nh;
                }
                e.Use();
                return true;
            }
            if (e.type == EventType.MouseUp && _consoleResizing)
            {
                _consoleResizing = false;
                e.Use();
                return true;
            }
            return _consoleResizing;
        }

        private void DrawBezelFrame(Rect r, bool hot)
        {
            // 只画边框，绝不覆盖内部（否则地图 RT 会被整块盖黑）。
            Color dark = new Color(0.015f, 0.018f, 0.02f, 0.98f);
            Color metal = new Color(0.14f, 0.15f, 0.155f, 1f);
            Color accent = hot ? ColAmber : new Color(0.33f, 0.34f, 0.32f, 1f);
            // 外层 4px
            FillRect(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, 4f), dark);
            FillRect(new Rect(r.x - 4f, r.yMax, r.width + 8f, 4f), dark);
            FillRect(new Rect(r.x - 4f, r.y - 4f, 4f, r.height + 8f), dark);
            FillRect(new Rect(r.xMax, r.y - 4f, 4f, r.height + 8f), dark);
            // 金属 2px
            FillRect(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, 2f), metal);
            FillRect(new Rect(r.x - 4f, r.yMax + 2f, r.width + 8f, 2f), metal);
            FillRect(new Rect(r.x - 4f, r.y - 4f, 2f, r.height + 8f), metal);
            FillRect(new Rect(r.xMax + 2f, r.y - 4f, 2f, r.height + 8f), metal);
            // 内圈 1px 高光/琥珀
            FillRect(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, 1f), accent);
            FillRect(new Rect(r.x - 1f, r.yMax, r.width + 2f, 1f), accent);
            FillRect(new Rect(r.x - 1f, r.y - 1f, 1f, r.height + 2f), accent);
            FillRect(new Rect(r.xMax, r.y - 1f, 1f, r.height + 2f), accent);
            DrawScrew(new Vector2(r.x - 2f, r.y - 2f));
            DrawScrew(new Vector2(r.xMax + 2f, r.y - 2f));
            DrawScrew(new Vector2(r.x - 2f, r.yMax + 2f));
            DrawScrew(new Vector2(r.xMax + 2f, r.yMax + 2f));
        }

        private void DrawScrew(Vector2 p)
        {
            FillRect(new Rect(p.x - 2f, p.y - 2f, 5f, 5f), new Color(0.45f, 0.45f, 0.42f, 1f));
            FillRect(new Rect(p.x - 1f, p.y - 1f, 3f, 3f), new Color(0.08f, 0.08f, 0.08f, 1f));
            FillRect(new Rect(p.x - 1f, p.y, 2f, 1f), new Color(0.62f, 0.62f, 0.56f, 1f));
        }

        private void DrawInset(Rect r)
        {
            FillRect(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0.11f, 0.12f, 0.125f, 1f));
            FillRect(r, new Color(0.025f, 0.035f, 0.038f, 1f));
            FillRect(new Rect(r.x, r.y, r.width, 1f), new Color(0f, 0f, 0f, 1f));
            FillRect(new Rect(r.x, r.y, 1f, r.height), new Color(0f, 0f, 0f, 1f));
        }

        private void DrawGrip(Rect r)
        {
            FillRect(r, new Color(0.07f, 0.08f, 0.085f, 0.95f));
            GUI.Label(new Rect(r.x - 42f, r.y + 3f, 40f, 14f), "SIZE", _mcpHint);
            for (int i = 0; i < 3; i++)
            {
                FillRect(new Rect(r.x + 4f + i * 4f, r.yMax - 4f, 3f, 1f), ColAmber);
                FillRect(new Rect(r.xMax - 4f, r.y + 4f + i * 4f, 1f, 3f), ColAmber);
            }
        }

        // ───────────────────────── 单位 ─────────────────────────
        private static string GameSpeed(float mps)
        {
            try { return Jundroo.Common.Math.Units.Format(mps, Jundroo.Common.Math.UnitType.Speed, false, false, "0", false); }
            catch { return ""; }
        }

        private static string GameAltitude(float metres)
        {
            try { return Jundroo.Common.Math.Units.Format(metres, Jundroo.Common.Math.UnitType.ShortDistance, false, false, "0", false); }
            catch { return ""; }
        }

        private static string GameVerticalSpeed(float mps)
        {
            try { return Jundroo.Common.Math.Units.Format(mps, Jundroo.Common.Math.UnitType.VerticalSpeed, false, false, "0", false); }
            catch { return ""; }
        }

        private static string GameVerticalSpeedUnit(float mps)
        {
            try
            {
                string num = Jundroo.Common.Math.Units.Format(mps, Jundroo.Common.Math.UnitType.VerticalSpeed, false, false, "0.#", false);
                string suffix = "ft/min";
                Jundroo.Common.Math.UnitSystem sys = Jundroo.Common.Math.Units.CurrentUnitSystem;
                if (sys != null && string.Equals(sys.Name, "Metric", StringComparison.OrdinalIgnoreCase))
                {
                    suffix = "m/s";
                }
                return num + " " + suffix;
            }
            catch { return ""; }
        }
    }
}
