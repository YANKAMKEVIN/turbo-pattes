using System;

namespace TurboPattes.Game.UI.Theme
{
    /// <summary>
    /// Mouvement signature au repos (code pur, testé) : un coin d'autocollant se décolle doucement, reste levé un
    /// instant puis se recolle d'un coup sec, toutes les <see cref="Period"/> secondes. Le reste du temps il est collé.
    /// </summary>
    public static class PaddockMotion
    {
        public const float Period = 4.5f;
        const float Lift = 0.55f, Hold = 0.45f, Snap = 0.12f;

        /// <summary>Part décollée, de 0 (collé) à 1 (coin le plus levé), à l'instant <paramref name="time"/> (secondes).</summary>
        public static float Peel(float time)
        {
            float t = time % Period;
            if (t < 0f) t += Period;
            if (t < Lift) return Smooth(t / Lift);
            t -= Lift;
            if (t < Hold) return 1f;
            t -= Hold;
            if (t < Snap) return 1f - Smooth(t / Snap);
            return 0f;
        }

        static float Smooth(float x)
        {
            x = Math.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }
    }
}
