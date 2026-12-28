using System.Collections.Generic;
using UnityEngine;

// Мелкие вспомогательные функции
public static class Util
{
    public static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
        }
    }

    public static T Pick<T>(IList<T> list)
    {
        return list[Random.Range(0, list.Count)];
    }

    public static string Mmss(float sec)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(sec));
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}

// Простая физика "квадратиками": персонаж-прямоугольник и список твёрдых прямоугольников.
// Используется и в платформере (общага/дорога), и в лабиринте, и на беговой дорожке.
public static class Phys
{
    const float Eps = 0.001f;

    public static bool Overlap(Vector2 pos, Vector2 size, Rect r)
    {
        return pos.x + size.x / 2f > r.xMin + Eps && pos.x - size.x / 2f < r.xMax - Eps &&
               pos.y + size.y / 2f > r.yMin + Eps && pos.y - size.y / 2f < r.yMax - Eps;
    }

    // Двигает тело на vel*dt, выталкивая из стен. Возвращает true, если тело стоит на земле.
    public static bool Move(ref Vector2 pos, ref Vector2 vel, Vector2 size, List<Rect> solids, float dt)
    {
        bool grounded = false;

        pos.x += vel.x * dt;
        for (int i = 0; i < solids.Count; i++)
        {
            Rect s = solids[i];
            if (!Overlap(pos, size, s)) continue;
            if (vel.x > 0) pos.x = s.xMin - size.x / 2f;
            else if (vel.x < 0) pos.x = s.xMax + size.x / 2f;
            vel.x = 0;
        }

        pos.y += vel.y * dt;
        for (int i = 0; i < solids.Count; i++)
        {
            Rect s = solids[i];
            if (!Overlap(pos, size, s)) continue;
            if (vel.y <= 0) { pos.y = s.yMax + size.y / 2f; grounded = true; }
            else pos.y = s.yMin - size.y / 2f;
            vel.y = 0;
        }
        return grounded;
    }
}
