using System;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopPet;

/// <summary>
/// Finite state machine that decides what the cat does, where it walks, and
/// when it sleeps. It works entirely in screen pixels so it can roam across
/// monitors while never leaving the current monitor's working area.
/// </summary>
internal sealed class PetBrain
{
    public const int WindowSize = 96;
    public const int SpriteScale = 2;

    private const double AutoSleepSeconds = 75.0;
    private const double ChaseStopDistance = 64.0;
    private const double RunDistance = 240.0;
    private const double WalkSpeed = 58.0;
    private const double ChaseWalkSpeed = 108.0;
    private const double RunSpeed = 205.0;
    private const double PounceDuration = 0.52;

    // Offset from the window's top-left corner to the cat's visual center.
    private const int CenterOffsetX = WindowSize / 2;
    private const int CenterOffsetY = (WindowSize / 2) + 4;

    private readonly Random _random = new();

    private PointF _position;
    private PointF _velocity;
    private PointF _target;
    private PointF _pounceStart;
    private PointF _pounceDirection;
    private float _pounceTravel;

    private PetState _state = PetState.Idle;
    private PetMode _mode = PetMode.FreeRoam;

    private double _animationTime;
    private double _stateTime;
    private double _decisionTimer;
    private double _stateDuration;
    private double _idleCursorTime;
    private double _cursorSpeed;
    private double _pounceCooldown;
    private double _spookCooldown;
    private double _chaseHold;
    private double _pounceTime;

    private Point _lastCursor;
    private bool _hasCursor;
    private bool _dragging;

    public PetBrain(Point startLocation, Point initialCursor)
    {
        _position = new PointF(startLocation.X, startLocation.Y);
        _decisionTimer = 1.5;
        _lastCursor = initialCursor;
        _hasCursor = true;
        ClampToScreen();
    }

    public PetState State => _state;

    public PetMode Mode => _mode;

    public double AnimationTime => _animationTime;

    public bool Flip { get; private set; }

    public Point Location => new(
        (int)Math.Round(_position.X, MidpointRounding.AwayFromZero),
        (int)Math.Round(_position.Y, MidpointRounding.AwayFromZero));

    public bool IsDragging => _dragging;

    private PointF CatCenter => new(_position.X + CenterOffsetX, _position.Y + CenterOffsetY);

    public void Update(Point cursor, double deltaSeconds)
    {
        float dt = (float)Math.Clamp(deltaSeconds, 0.0, 0.25);
        if (dt <= 0f)
        {
            return;
        }

        _animationTime += dt;

        if (_dragging)
        {
            return;
        }

        _stateTime += dt;
        _pounceCooldown = Math.Max(0.0, _pounceCooldown - dt);
        _spookCooldown = Math.Max(0.0, _spookCooldown - dt);

        double cursorDx = cursor.X - _lastCursor.X;
        double cursorDy = cursor.Y - _lastCursor.Y;
        double cursorMoved = Math.Sqrt((cursorDx * cursorDx) + (cursorDy * cursorDy));

        if (!_hasCursor)
        {
            _hasCursor = true;
            cursorMoved = 0.0;
            _lastCursor = cursor;
        }

        if (cursorMoved > 2.0)
        {
            _idleCursorTime = 0.0;
        }
        else
        {
            _idleCursorTime += dt;
        }

        double instantSpeed = cursorMoved / dt;
        _cursorSpeed = (_cursorSpeed * 0.72) + (instantSpeed * 0.28);
        _lastCursor = cursor;

        PointF center = CatCenter;
        double distanceToCursor = Distance(center, cursor);

        if (_state == PetState.Sleep && _mode != PetMode.Sleep && cursorMoved > 6.0)
        {
            SetState(PetState.Idle);
        }

        if (_spookCooldown <= 0.0 &&
            _cursorSpeed > 1650.0 &&
            distanceToCursor < 155.0 &&
            _mode != PetMode.Chase &&
            _state != PetState.Pounce &&
            _state != PetState.Spooked)
        {
            _spookCooldown = 5.0;
            _velocity = PointF.Empty;
            SetState(PetState.Spooked);
        }

        if (_mode == PetMode.FreeRoam &&
            _idleCursorTime > AutoSleepSeconds &&
            _state != PetState.Sleep &&
            _state != PetState.Pounce &&
            _state != PetState.Spooked &&
            _state != PetState.Meow)
        {
            _velocity = PointF.Empty;
            SetState(PetState.Sleep);
        }

        // The cat cannot leave its monitor's working area, so chase the nearest
        // point it can reach. Otherwise it would walk against the edge forever
        // when the cursor is over the taskbar or on another monitor.
        PointF chaseTarget = ClampToReachable(cursor, WorkingAreaFor(center));
        double chaseDistance = Distance(center, chaseTarget);

        switch (_state)
        {
            case PetState.Idle:
                UpdateIdle(dt, chaseTarget, center, chaseDistance);
                break;

            case PetState.Walk:
                UpdateWalk(dt, chaseTarget);
                break;

            case PetState.RunChase:
                UpdateRunChase(dt, chaseTarget, chaseDistance);
                break;

            case PetState.Pounce:
                UpdatePounce(dt);
                break;

            case PetState.Groom:
            case PetState.Scratch:
            case PetState.Spooked:
            case PetState.Meow:
                _velocity = PointF.Empty;
                if (_stateTime >= _stateDuration)
                {
                    SetState(PetState.Idle);
                }

                break;

            case PetState.Sleep:
                _velocity = PointF.Empty;
                break;
        }

        ClampToScreen();
    }

    public void SetMode(PetMode mode)
    {
        // Sleep can be requested again while the cat is awake after a scare.
        if (_mode == mode && (mode != PetMode.Sleep || _state == PetState.Sleep))
        {
            return;
        }

        _mode = mode;
        _idleCursorTime = 0.0;
        _spookCooldown = 2.0;

        if (mode == PetMode.Sleep)
        {
            _velocity = PointF.Empty;
            SetState(PetState.Sleep);
            return;
        }

        if (_state == PetState.Sleep || _state == PetState.Pounce || _state == PetState.Spooked || _state == PetState.Meow)
        {
            SetState(PetState.Idle);
        }
        else if (mode == PetMode.FreeRoam && (_state == PetState.Walk || _state == PetState.RunChase))
        {
            SetState(PetState.Idle);
        }

        _chaseHold = 0.0;
    }

    public void Poke()
    {
        _idleCursorTime = 0.0;
        _velocity = PointF.Empty;

        if (_mode == PetMode.Sleep)
        {
            _mode = PetMode.FreeRoam;
        }

        if (_state == PetState.Sleep || _state == PetState.Spooked)
        {
            SetState(PetState.Meow);
        }
        else if (_state == PetState.Meow)
        {
            SetState(PetState.Spooked);
        }
        else
        {
            SetState(PetState.Meow);
        }
    }

    public void RequestGroom()
    {
        _idleCursorTime = 0.0;
        _velocity = PointF.Empty;

        if (_mode == PetMode.Sleep)
        {
            _mode = PetMode.FreeRoam;
        }

        if (_state != PetState.Pounce)
        {
            SetState(PetState.Groom);
        }
    }

    public void SetDragging(bool dragging)
    {
        if (_dragging == dragging)
        {
            return;
        }

        _dragging = dragging;
        _velocity = PointF.Empty;
        _idleCursorTime = 0.0;

        if (dragging)
        {
            if (_mode == PetMode.Sleep)
            {
                _mode = PetMode.FreeRoam;
            }

            SetState(PetState.Spooked);
        }
        else
        {
            ClampToScreen();
            SetState(PetState.Meow);
        }
    }

    public void SyncLocation(Point location, bool clamp)
    {
        _position = new PointF(location.X, location.Y);

        if (clamp)
        {
            ClampToScreen();
        }
    }

    private void UpdateIdle(float dt, PointF cursor, PointF center, double distanceToCursor)
    {
        if (_mode == PetMode.Chase)
        {
            if (distanceToCursor > ChaseStopDistance + 26.0)
            {
                SetState(distanceToCursor > RunDistance ? PetState.RunChase : PetState.Walk);
                return;
            }

            FaceTowards(cursor, center);
            _chaseHold += dt;

            if (_pounceCooldown <= 0.0 &&
                _chaseHold > 0.55 &&
                distanceToCursor < 130.0 &&
                distanceToCursor > 18.0)
            {
                StartPounce(cursor);
            }

            return;
        }

        _decisionTimer -= dt;
        if (_decisionTimer > 0.0)
        {
            return;
        }

        if (_mode == PetMode.Sleep)
        {
            // Something woke the cat up; settle down again.
            SetState(PetState.Sleep);
        }
        else
        {
            ChooseFreeAction(center);
        }
    }

    private void UpdateWalk(float dt, PointF cursor)
    {
        PointF target;
        double speed;
        double stopDistance;

        if (_mode == PetMode.Chase)
        {
            target = cursor;
            speed = ChaseWalkSpeed;
            stopDistance = ChaseStopDistance;

            if (Distance(CatCenter, cursor) > RunDistance)
            {
                SetState(PetState.RunChase);
                return;
            }
        }
        else
        {
            target = _target;
            speed = WalkSpeed;
            stopDistance = 6.0;
        }

        if (Distance(CatCenter, target) <= stopDistance + 7.0)
        {
            _velocity = PointF.Empty;
            SetState(PetState.Idle);
            return;
        }

        MoveTowards(target, (float)speed, dt, (float)stopDistance);

        if (_mode == PetMode.FreeRoam && _stateTime > 14.0)
        {
            SetState(PetState.Idle);
        }
    }

    private void UpdateRunChase(float dt, PointF cursor, double distanceToCursor)
    {
        if (distanceToCursor < RunDistance - 45.0)
        {
            SetState(PetState.Walk);
            return;
        }

        MoveTowards(cursor, (float)RunSpeed, dt, (float)ChaseStopDistance);

        if (Distance(CatCenter, cursor) < ChaseStopDistance + 18.0)
        {
            SetState(PetState.Idle);
        }
    }

    private void UpdatePounce(float dt)
    {
        _pounceTime += dt;
        float t = (float)Math.Clamp(_pounceTime / PounceDuration, 0.0, 1.0);
        float eased = 1f - ((1f - t) * (1f - t));

        _position = new PointF(
            _pounceStart.X + (_pounceDirection.X * _pounceTravel * eased),
            _pounceStart.Y + (_pounceDirection.Y * _pounceTravel * eased));

        if (Math.Abs(_pounceDirection.X) > 0.05f)
        {
            Flip = _pounceDirection.X < 0f;
        }

        if (t >= 1f)
        {
            _velocity = PointF.Empty;
            SetState(PetState.Idle);
        }
    }

    private void ChooseFreeAction(PointF center)
    {
        double roll = _random.NextDouble();

        if (roll < 0.56)
        {
            _target = PickWanderTarget(center);
            SetState(PetState.Walk);
        }
        else if (roll < 0.78)
        {
            SetState(PetState.Groom);
        }
        else if (roll < 0.90)
        {
            SetState(PetState.Scratch);
        }
        else
        {
            _decisionTimer = 1.4 + (_random.NextDouble() * 2.2);
        }
    }

    private PointF PickWanderTarget(PointF center)
    {
        Rectangle area = WorkingAreaFor(center);
        float x = area.Left + (float)(_random.NextDouble() * area.Width);
        int verticalWindow = Math.Max(24, Math.Min(180, area.Height / 3));
        float y = center.Y - verticalWindow + (float)(_random.NextDouble() * verticalWindow * 2.0);

        return ClampToReachable(new PointF(x, y), area);
    }

    /// <summary>
    /// Moves a point to the nearest position the cat's center can occupy while
    /// the whole window stays inside <paramref name="area"/>.
    /// </summary>
    private static PointF ClampToReachable(PointF point, Rectangle area)
    {
        int minX = area.Left + CenterOffsetX;
        int maxX = Math.Max(minX, area.Right - WindowSize + CenterOffsetX);
        int minY = area.Top + CenterOffsetY;
        int maxY = Math.Max(minY, area.Bottom - WindowSize + CenterOffsetY);

        return new PointF(Math.Clamp(point.X, minX, maxX), Math.Clamp(point.Y, minY, maxY));
    }

    private void StartPounce(PointF cursor)
    {
        PointF center = CatCenter;
        float dx = cursor.X - center.X;
        float dy = cursor.Y - center.Y;
        float distance = MathF.Sqrt((dx * dx) + (dy * dy));

        if (distance < 0.01f)
        {
            return;
        }

        _pounceDirection = new PointF(dx / distance, dy / distance);
        _pounceTravel = Math.Clamp(distance - 48f, 0f, 42f);
        _pounceStart = _position;
        _pounceTime = 0.0;
        _pounceCooldown = 3.2 + (_random.NextDouble() * 2.2);
        _velocity = PointF.Empty;

        if (Math.Abs(_pounceDirection.X) > 0.05f)
        {
            Flip = _pounceDirection.X < 0f;
        }

        SetState(PetState.Pounce);
    }

    private void MoveTowards(PointF target, float speed, float dt, float stopDistance)
    {
        PointF center = CatCenter;
        float dx = target.X - center.X;
        float dy = target.Y - center.Y;
        float distance = MathF.Sqrt((dx * dx) + (dy * dy));

        if (distance <= stopDistance)
        {
            _velocity = PointF.Empty;
            return;
        }

        float nx = dx / distance;
        float ny = dy / distance;
        float slowDown = Math.Clamp((distance - stopDistance) / 75f, 0.16f, 1f);
        float desiredX = nx * speed * slowDown;
        float desiredY = ny * speed * slowDown;
        float blend = 1f - MathF.Exp(-13f * dt);

        _velocity.X += (desiredX - _velocity.X) * blend;
        _velocity.Y += (desiredY - _velocity.Y) * blend;

        _position.X += _velocity.X * dt;
        _position.Y += _velocity.Y * dt;

        if (Math.Abs(_velocity.X) > 12f)
        {
            Flip = _velocity.X < 0f;
        }
    }

    private void FaceTowards(PointF cursor, PointF center)
    {
        if (cursor.X < center.X - 4f)
        {
            Flip = true;
        }
        else if (cursor.X > center.X + 4f)
        {
            Flip = false;
        }
    }

    private void SetState(PetState state)
    {
        if (_state == state)
        {
            return;
        }

        _state = state;
        _stateTime = 0.0;
        _animationTime = 0.0;
        _chaseHold = 0.0;

        switch (state)
        {
            case PetState.Idle:
                _decisionTimer = 1.4 + (_random.NextDouble() * 2.6);
                break;

            case PetState.Groom:
                _stateDuration = 2.7;
                break;

            case PetState.Scratch:
                _stateDuration = 2.1;
                break;

            case PetState.Spooked:
                _stateDuration = 1.45;
                break;

            case PetState.Meow:
                _stateDuration = 1.35;
                break;

            case PetState.Sleep:
                _velocity = PointF.Empty;
                break;
        }
    }

    private void ClampToScreen()
    {
        Rectangle area = WorkingAreaFor(CatCenter);
        float minX = area.Left;
        float maxX = Math.Max(minX, area.Right - WindowSize);
        float minY = area.Top;
        float maxY = Math.Max(minY, area.Bottom - WindowSize);

        if (_position.X < minX)
        {
            _position.X = minX;
            _velocity.X = 0f;
        }
        else if (_position.X > maxX)
        {
            _position.X = maxX;
            _velocity.X = 0f;
        }

        if (_position.Y < minY)
        {
            _position.Y = minY;
            _velocity.Y = 0f;
        }
        else if (_position.Y > maxY)
        {
            _position.Y = maxY;
            _velocity.Y = 0f;
        }
    }

    private static Rectangle WorkingAreaFor(PointF center)
    {
        Point point = new((int)center.X, (int)center.Y);
        Rectangle area = Screen.FromPoint(point).WorkingArea;

        if (area.Width < WindowSize || area.Height < WindowSize)
        {
            Screen? primary = Screen.PrimaryScreen;
            if (primary != null)
            {
                area = primary.WorkingArea;
            }
        }

        return area;
    }

    private static double Distance(PointF a, PointF b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }
}
