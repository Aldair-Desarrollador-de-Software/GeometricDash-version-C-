using System;
using System.Collections.Generic;

namespace PulseDash
{
    public enum ObstacleKind { Spike, Block }

    public class Obstacle
    {
        public ObstacleKind Kind;
        public float X, Y, Width, Height;

        public Obstacle(ObstacleKind kind, float x, float y, float width, float height)
        {
            Kind = kind;
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    // Genera el nivel con patrones fijos (semilla constante), asi el nivel
    // es siempre el mismo y el jugador puede aprenderlo, como en los juegos
    // de ritmo clasicos. La dificultad sube poco a poco.
    public static class LevelBuilder
    {
        public const int Tile = 40;
        public const int GroundY = 360;

        static void Spike(List<Obstacle> l, float x)
        {
            l.Add(new Obstacle(ObstacleKind.Spike, x, GroundY - Tile, Tile, Tile));
        }

        static void Block(List<Obstacle> l, float x, int tilesW, int tilesH)
        {
            l.Add(new Obstacle(ObstacleKind.Block, x, GroundY - tilesH * Tile, tilesW * Tile, tilesH * Tile));
        }

        public static List<Obstacle> Build(out float endX)
        {
            List<Obstacle> l = new List<Obstacle>();
            Random rnd = new Random(2012);
            const int count = 48;
            float x = 16 * Tile;
            int last = -1;

            for (int i = 0; i < count; i++)
            {
                // Al inicio solo patrones faciles (0..2); luego se desbloquean todos (0..7)
                int pool = 3 + (i * 6) / count;
                int pat = rnd.Next(pool);
                if (pat == last && pool > 1)
                {
                    pat = (pat + 1) % pool;
                }
                last = pat;

                int width;
                switch (pat)
                {
                    case 0: // pico simple
                        Spike(l, x);
                        width = 1;
                        break;
                    case 1: // pico doble
                        Spike(l, x);
                        Spike(l, x + Tile);
                        width = 2;
                        break;
                    case 2: // bloque
                        Block(l, x, 1, 1);
                        width = 1;
                        break;
                    case 3: // pico triple
                        Spike(l, x);
                        Spike(l, x + Tile);
                        Spike(l, x + 2 * Tile);
                        width = 3;
                        break;
                    case 4: // bloque y luego un pico
                        Block(l, x, 1, 1);
                        Spike(l, x + 3 * Tile);
                        width = 4;
                        break;
                    case 5: // plataforma larga y pico triple
                        Block(l, x, 4, 1);
                        Spike(l, x + 6 * Tile);
                        Spike(l, x + 7 * Tile);
                        Spike(l, x + 8 * Tile);
                        width = 9;
                        break;
                    case 6: // escalera: bloque, bloque alto y pico
                        Block(l, x, 1, 1);
                        Block(l, x + 3 * Tile, 2, 2);
                        Spike(l, x + 7 * Tile);
                        width = 8;
                        break;
                    default: // pico, espacio, pico doble
                        Spike(l, x);
                        Spike(l, x + 6 * Tile);
                        Spike(l, x + 7 * Tile);
                        width = 8;
                        break;
                }

                int gap = 6 + rnd.Next(3);
                if (i >= count / 2)
                {
                    gap -= 1;
                }
                x += (width + gap) * Tile;
            }

            endX = x + 6 * Tile;
            return l;
        }
    }
}
