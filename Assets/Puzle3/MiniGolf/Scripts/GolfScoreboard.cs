using UnityEngine;

namespace MiniGolf
{
    /// <summary>Actualiza el marcador físico del jardín sin depender del texto flotante antiguo.</summary>
    [ExecuteAlways]
    public sealed class GolfScoreboard : MonoBehaviour
    {
        public TextMesh strokes;
        public TextMesh status;
        public Material depthTextMaterial;

        bool experienceComplete;
        MaterialPropertyBlock textureBlock;

        void OnEnable()
        {
            Font.textureRebuilt += RefreshFontTexture;
            ApplyTextMaterial();
        }

        void OnDisable()
        {
            Font.textureRebuilt -= RefreshFontTexture;
        }

        void RefreshFontTexture(Font rebuiltFont)
        {
            ApplyTextMaterial();
        }

        void ApplyTextMaterial()
        {
            if (!depthTextMaterial) return;
            if (textureBlock == null) textureBlock = new MaterialPropertyBlock();
            // Aplicamos a cada texto el material que respeta la profundidad de las paredes.
            foreach (TextMesh label in GetComponentsInChildren<TextMesh>(true))
            {
                if (!label.font) continue;
                MeshRenderer renderer = label.GetComponent<MeshRenderer>();
                if (!renderer) continue;
                if (renderer.sharedMaterial != depthTextMaterial)
                    renderer.sharedMaterial = depthTextMaterial;
                Texture atlas = label.font.material.mainTexture;
                if (!atlas) continue;
                renderer.GetPropertyBlock(textureBlock);
                textureBlock.SetTexture("_MainTex", atlas);
                renderer.SetPropertyBlock(textureBlock);
            }
        }

        public void Display(int strokeCount, bool ballHoled)
        {
            if (strokes) strokes.text = strokeCount.ToString("00");
            if (!status) return;

            bool complete = experienceComplete || ballHoled;
            // Actualizamos el mensaje del marcador según el estado de la partida.
            status.text = complete ? "EXPERIENCIA\nCOMPLETADA" : "EN JUEGO";
            status.characterSize = complete ? 0.012f : 0.019f;
            status.color = complete
                ? new Color(1f, 0.83f, 0.47f)
                : new Color(0.94f, 0.91f, 0.81f);
        }

        public void CompleteExperience(int strokeCount)
        {
            experienceComplete = true;
            Display(strokeCount, true);
        }
    }
}
