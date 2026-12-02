using UnityEngine;

namespace PixelSurvivor
{
    public sealed class CombatDamageNumber : MonoBehaviour
    {
        const int MaxVisible = 48;
        static int visible;
        TextMesh label;
        Vector3 origin;
        float age;
        float lifetime;
        bool critical;

        public static void Show(GameManager game, Vector3 position, float radius, float damage, bool isCritical)
        {
            if (visible >= MaxVisible || game == null) return;
            var root = new GameObject("Damage Number");
            root.transform.SetParent(game.RuntimeRoot, false);
            root.transform.position = position + Vector3.up * (radius + .35f) + Vector3.back;
            var number = root.AddComponent<CombatDamageNumber>();
            number.Initialize(Mathf.CeilToInt(damage), isCritical);
        }

        void Initialize(int damage, bool isCritical)
        {
            visible++;
            critical = isCritical;
            origin = transform.position;
            origin.x += Random.Range(-.18f, .18f);
            lifetime = critical ? .85f : .62f;
            label = gameObject.AddComponent<TextMesh>();
            label.font = KoreanText.Font;
            label.text = critical ? "치명타! " + damage : damage.ToString();
            label.fontSize = 48;
            label.characterSize = critical ? .105f : .078f;
            label.fontStyle = critical ? FontStyle.Bold : FontStyle.Normal;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = critical ? new Color(1f, .74f, .18f) : Color.white;
            var renderer = GetComponent<MeshRenderer>();
            renderer.material = label.font.material;
            renderer.sortingOrder = 100;
        }

        void Update()
        {
            age += Time.deltaTime;
            float progress = age / lifetime;
            if (progress >= 1f) { Destroy(gameObject); return; }
            float rise = critical ? 1.35f : .9f;
            transform.position = origin + new Vector3(0, rise * (1f - (1f - progress) * (1f - progress)), 0);
            float pop = critical ? Mathf.Lerp(1.45f, 1f, Mathf.Clamp01(progress * 7f)) : 1f;
            transform.localScale = Vector3.one * pop;
            var color = label.color;
            color.a = Mathf.Clamp01((1f - progress) * 3f);
            label.color = color;
        }

        void OnDestroy() { visible = Mathf.Max(0, visible - 1); }
    }
}
