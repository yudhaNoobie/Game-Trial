using TMPro;
using UnityEngine;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Ground ring, floating status icon, and tint for targeting / trance feedback.
    /// </summary>
    public sealed class NPCStatusVisuals : MonoBehaviour
    {
        [SerializeField] Renderer ringRenderer;
        [SerializeField] TMP_Text statusIcon;
        [SerializeField] Renderer tintRenderer;
        [SerializeField] Color targetedColor = new Color(0.72f, 0.42f, 1f, 0.9f);
        [SerializeField] Color hypnotizedColor = new Color(0.55f, 0.28f, 0.95f, 0.95f);
        [SerializeField] Color alertColor = new Color(1f, 0.78f, 0.2f, 0.95f);
        [SerializeField] Color sleepColor = new Color(0.45f, 0.7f, 1f, 0.9f);
        [SerializeField] Color frozenColor = new Color(0.75f, 0.85f, 1f, 0.95f);

        bool _targeted;
        NPCHypnosisState _state;
        Color _baseTint = Color.white;

        public void Configure(Renderer ring, TMP_Text icon, Renderer tint)
        {
            ringRenderer = ring;
            statusIcon = icon;
            tintRenderer = tint;
            if (tintRenderer != null)
            {
                _baseTint = ReadColor(tintRenderer);
            }

            SetTargeted(false);
            Refresh(GetComponent<NPCHypnosisState>());
        }

        public void BindTintRenderer(Renderer tint)
        {
            tintRenderer = tint;
            if (tintRenderer != null)
            {
                _baseTint = ReadColor(tintRenderer);
            }

            Refresh(_state != null ? _state : GetComponent<NPCHypnosisState>());
        }

        public void SetTargeted(bool targeted)
        {
            _targeted = targeted;
            Refresh(_state != null ? _state : GetComponent<NPCHypnosisState>());
        }

        public void Refresh(NPCHypnosisState state)
        {
            _state = state;
            NpcControlState control = state != null ? state.State : NpcControlState.Normal;
            bool showRing = _targeted || control != NpcControlState.Normal;
            if (ringRenderer != null)
            {
                ringRenderer.enabled = showRing;
                ApplyColor(ringRenderer, ColorFor(control));
            }

            if (statusIcon != null)
            {
                statusIcon.text = IconFor(control, state);
                statusIcon.color = ColorFor(control);
                statusIcon.gameObject.SetActive(showRing || control == NpcControlState.Alert);
            }

            if (tintRenderer != null)
            {
                Color tint = control == NpcControlState.Normal && !_targeted
                    ? _baseTint
                    : Color.Lerp(_baseTint, ColorFor(control), 0.45f);
                ApplyColor(tintRenderer, tint);
            }
        }

        void LateUpdate()
        {
            if (statusIcon == null || Camera.main == null)
            {
                return;
            }

            Transform iconTransform = statusIcon.transform;
            Vector3 toCam = iconTransform.position - Camera.main.transform.position;
            if (toCam.sqrMagnitude > 0.0001f)
            {
                iconTransform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
            }
        }

        Color ColorFor(NpcControlState state)
        {
            switch (state)
            {
                case NpcControlState.Alert: return alertColor;
                case NpcControlState.Hypnotized: return hypnotizedColor;
                case NpcControlState.Sleeping: return sleepColor;
                case NpcControlState.Frozen: return frozenColor;
                default: return targetedColor;
            }
        }

        static string IconFor(NpcControlState state, NPCHypnosisState hypnosis)
        {
            switch (state)
            {
                case NpcControlState.Alert: return "!";
                case NpcControlState.Hypnotized:
                    return hypnosis != null ? "Lv" + hypnosis.HypnosisLevel : "T";
                case NpcControlState.Sleeping: return "z";
                case NpcControlState.Frozen: return "*";
                default: return "o";
            }
        }

        static void ApplyColor(Renderer renderer, Color color)
        {
            Material mat = renderer.material;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
        }

        static Color ReadColor(Renderer renderer)
        {
            Material mat = renderer.sharedMaterial;
            if (mat != null && mat.HasProperty("_BaseColor"))
            {
                return mat.GetColor("_BaseColor");
            }

            return renderer.sharedMaterial != null ? renderer.sharedMaterial.color : Color.white;
        }
    }
}
