using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class MinionHealthBars : MonoBehaviour
    {
        public ArenaHud Hud;
        public RectTransform BarPrefab;
        public float HeadOffset = .18f;
        readonly Dictionary<UnitActor, RectTransform> bars = new();
        readonly Stack<RectTransform> pool = new();
        readonly List<UnitActor> removed = new();
        Camera world;
        RectTransform root;

        void Start() { world = Camera.main; root = (RectTransform)transform; }

        void LateUpdate()
        {
            if (!Hud.Session || !world || !BarPrefab) return;
            removed.Clear();
            foreach (var entry in bars)
                if (!entry.Key || !entry.Key.Vitals.Alive || !Hud.Session.Units.Contains(entry.Key)) removed.Add(entry.Key);
            foreach (var unit in removed)
            {
                var bar = bars[unit];
                bar.gameObject.SetActive(false);
                pool.Push(bar);
                bars.Remove(unit);
            }
            foreach (var unit in Hud.Session.Units)
            {
                if (!unit || unit.Team != Allegiance.Minion || !unit.Vitals.Alive) continue;
                if (!bars.TryGetValue(unit, out var bar))
                {
                    bar = pool.Count > 0 ? pool.Pop() : Instantiate(BarPrefab, root);
                    bars.Add(unit, bar);
                }
                Vector3 head = unit.Graphics ? new Vector3(unit.transform.position.x, unit.Graphics.bounds.max.y + HeadOffset, 0) : unit.transform.position + Vector3.up;
                Vector3 screen = world.WorldToScreenPoint(head);
                bool visible = screen.z > 0 && screen.x > 0 && screen.x < Screen.width && screen.y > 0 && screen.y < Screen.height && Hud.Session.Phase != ArenaPhase.Defeated;
                bar.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen,
                    Hud.Canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Hud.Canvas.worldCamera, out var local);
                bar.anchoredPosition = local;
                var fill = bar.GetChild(0).GetComponent<Image>();
                float fraction = unit.Vitals.MaxHealth > 0 ? unit.Vitals.Health / unit.Vitals.MaxHealth : 0;
                fill.fillAmount = fraction;
                fill.color = fraction < .3f ? new Color(1, .39f, .35f) : new Color(.25f, .95f, .5f);
            }
        }
    }
}
