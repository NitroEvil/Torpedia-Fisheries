using Brutal.Numerics;
using Torpedia;

namespace TorpediaFisheries;

/// <summary>
/// The fish drawn in a tank's water. Each is built from the parts of one of the game's small fish and moves by the
/// rules those follow in the sea: it wanders to a point mostly to one side of it, drifts across its heading, turns to
/// face the way it swims, and beats its tail and fins harder the faster it goes. Without power the fish only bob in
/// place, and dead ones float belly up at the surface.
/// </summary>
internal sealed class TankSchool
{
    internal const int Size = 5;

    // The water a fish's middle keeps to, in cells from the tank's origin.
    private const float _left = -0.1f;

    private const float _right = 1.1f;

    private const float _bottom = 0.14f;

    private const float _top = 0.88f;

    private const float _surface = 0.93f;

    // The game draws its fish at a fifth of their sprites' size; a tank's are smaller still.
    private const float _scale = 0.08f;

    private const float _cruise = 0.25f;

    private const float _steer = 3f;

    private const float _arrive = 0.08f;

    private const float _climb = 0.25f;

    private const float _driftSpeed = 0.03f;

    private const float _driftFrequency = 2f;

    private const float _idleSpeed = 0.03f;

    private const float _idleFrequency = 0.8f;

    private const float _turnBand = 0.15f;

    private const float _maxPitch = 0.5f;

    // Where each part sits on an unscaled fish that faces left, as the game's fish defs have them.
    private static readonly (string Name, float X, float Y)[] _parts =
    [
        ("Body", 0f, 0f),
        ("Tail", 1.75f, 0f),
        ("UpperFin", -0.15f, 1.23f),
        ("LowerFin", -0.15f, -0.68f),
        ("Eye", -1.27f, 0.46f),
    ];

    private readonly Thing _owner;

    private readonly Swimmer[] _fish = new Swimmer[Size];

    internal TankSchool(Thing owner)
    {
        _owner = owner;
        for (int i = 0; i < Size; i++)
        {
            Swimmer fish = new()
            {
                Handles = Array.ConvertAll(_parts, part => owner.FindHandleIndex($"Fish{i}{part.Name}")),
                X = Between(_left, _right),
                Y = Between(_bottom, _top),
                Phase = Between(0f, MathF.Tau),
                Scale = _scale * Between(0.85f, 1.15f),
                Pace = Between(0.7f, 1.3f),
            };
            Aim(fish);
            fish.FacesRight = fish.TargetX > fish.X;
            _fish[i] = fish;
        }
    }

    internal int Drawn { get; private set; }

    internal bool BellyUp { get; private set; }

    /// <summary>
    /// How often a fish has turned to face the other way.
    /// </summary>
    internal int Turns { get; private set; }

    internal float FirstX => _fish[0].X;

    /// <summary>
    /// A fish turns once its heading leans clearly the other way, so one that swims straight up or down does not flicker.
    /// </summary>
    internal static bool FacesRight(bool facesRight, float headingX) => headingX > _turnBand || (facesRight && headingX >= -_turnBand);

    internal void Show(int count, bool dead, bool swimming, float seconds)
    {
        Drawn = Math.Min(count, Size);
        BellyUp = dead;
        for (int i = 0; i < Size; i++)
        {
            Swimmer fish = _fish[i];
            bool shown = i < Drawn;
            foreach (int handle in fish.Handles)
            {
                if (handle >= 0)
                {
                    _owner.Sprites![handle].Enabled = shown;
                }
            }
            if (!shown)
            {
                continue;
            }
            if (dead)
            {
                Place(fish, _left + (_right - _left) * (i + 0.5f) / Drawn, _surface, (fish.Phase - MathF.PI) * 0.05f, -fish.Scale, 1f, 0f);
                continue;
            }
            float effort = Swim(fish, swimming, seconds);
            fish.TailBeats += (0.3f + 0.45f * effort) * seconds;
            float beat = fish.TailBeats * MathF.Tau + fish.Phase;
            // Seen from the side, a tail swung towards the viewer is a narrower tail.
            float tail = MathF.Cos(float.DegreesToRadians(35f + 25f * effort) * MathF.Sin(beat));
            float fins = float.DegreesToRadians(6f + 6.5f * effort) * MathF.Sin(beat * 2f);
            Place(fish, fish.X, fish.Y, fish.FacesRight ? fish.Pitch : -fish.Pitch, fish.Scale, tail, fins);
        }
    }

    /// <summary>
    /// Moves the fish and returns how hard it swims, from 0 to 1.
    /// </summary>
    private float Swim(Swimmer fish, bool swimming, float seconds)
    {
        float time = (float)GameTime.ElapsedTime;
        float wantX;
        float wantY;
        if (swimming)
        {
            if (MathF.Abs(fish.TargetX - fish.X) + MathF.Abs(fish.TargetY - fish.Y) < _arrive)
            {
                Aim(fish);
            }
            float toX = fish.TargetX - fish.X;
            float toY = fish.TargetY - fish.Y;
            float speed = _cruise * fish.Pace / MathF.Max(MathF.Sqrt(toX * toX + toY * toY), 0.001f);
            wantX = toX * speed;
            wantY = toY * speed;
        }
        else
        {
            wantX = MathF.Cos(time * _idleFrequency * 0.7f + fish.Phase) * _idleSpeed * 0.3f;
            wantY = MathF.Sin(time * _idleFrequency + fish.Phase) * _idleSpeed;
        }
        float blend = MathF.Min(1f, _steer * seconds);
        fish.SpeedX += (wantX - fish.SpeedX) * blend;
        fish.SpeedY += (wantY - fish.SpeedY) * blend;
        float moving = MathF.Sqrt(fish.SpeedX * fish.SpeedX + fish.SpeedY * fish.SpeedY);
        float pitch = 0f;
        float driftX = 0f;
        float driftY = 0f;
        if (swimming && moving > 0.001f)
        {
            float headingX = fish.SpeedX / moving;
            float headingY = fish.SpeedY / moving;
            bool facesRight = FacesRight(fish.FacesRight, headingX);
            if (facesRight != fish.FacesRight)
            {
                fish.FacesRight = facesRight;
                Turns++;
            }
            pitch = Math.Clamp(MathF.Atan2(headingY, MathF.Abs(headingX)), -_maxPitch, _maxPitch);
            float drift = MathF.Sin(time * _driftFrequency + fish.Phase) * _driftSpeed;
            driftX = -headingY * drift;
            driftY = headingX * drift;
        }
        fish.Pitch += (pitch - fish.Pitch) * blend;
        fish.X = Math.Clamp(fish.X + (fish.SpeedX + driftX) * seconds, _left, _right);
        fish.Y = Math.Clamp(fish.Y + (fish.SpeedY + driftY) * seconds, _bottom, _top);
        return swimming ? Math.Clamp(moving / _cruise, 0f, 1f) : 0f;
    }

    /// <summary>
    /// Sets every part of a fish. A fish that faces right is the left-facing one mirrored, so its turn and its fins'
    /// swing run the other way.
    /// </summary>
    private void Place(Swimmer fish, float x, float y, float turn, float scaleY, float tail, float fins)
    {
        float scaleX = fish.FacesRight ? -fish.Scale : fish.Scale;
        (float sin, float cos) = MathF.SinCos(turn);
        for (int i = 0; i < _parts.Length; i++)
        {
            if (fish.Handles[i] < 0 || _owner.Sprites![fish.Handles[i]].CachedTransform is not { } part)
            {
                continue;
            }
            float offsetX = _parts[i].X * scaleX;
            float offsetY = _parts[i].Y * scaleY;
            float swing = _parts[i].Name switch { "UpperFin" => -fins, "LowerFin" => fins, _ => 0f };
            part.LocalPosition = new float2(x + offsetX * cos - offsetY * sin, y + offsetX * sin + offsetY * cos);
            part.LocalRotation = turn + (fish.FacesRight ? -swing : swing);
            part.LocalScale = new float2(_parts[i].Name == "Tail" ? scaleX * tail : scaleX, scaleY);
        }
    }

    private static void Aim(Swimmer fish)
    {
        fish.TargetX = Between(_left, _right);
        fish.TargetY = Math.Clamp(fish.Y + Between(-_climb, _climb) * MathF.Abs(fish.TargetX - fish.X), _bottom, _top);
    }

    private static float Between(float low, float high) => low + (high - low) * Random.Shared.NextSingle();

    private sealed class Swimmer
    {
        public required int[] Handles;

        public float X;

        public float Y;

        public float SpeedX;

        public float SpeedY;

        public float TargetX;

        public float TargetY;

        public float Pitch;

        public float Phase;

        public float Scale;

        public float Pace;

        public float TailBeats;

        public bool FacesRight;
    }
}
