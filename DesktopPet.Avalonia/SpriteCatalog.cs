using System;

namespace DesktopPet.Avalonia;

internal sealed class SpriteCatalog : IDisposable
{
    public SpriteCatalog()
    {
        Idle = SpriteFactory.CreateIdle();
        Walk = SpriteFactory.CreateWalk();
        RunChase = SpriteFactory.CreateRunChase();
        Pounce = SpriteFactory.CreatePounce();
        Sleep = SpriteFactory.CreateSleep();
        Groom = SpriteFactory.CreateGroom();
        Scratch = SpriteFactory.CreateScratch();
        Spooked = SpriteFactory.CreateSpooked();
        Meow = SpriteFactory.CreateMeow();
    }

    public AnimationClip Idle { get; }

    public AnimationClip Walk { get; }

    public AnimationClip RunChase { get; }

    public AnimationClip Pounce { get; }

    public AnimationClip Sleep { get; }

    public AnimationClip Groom { get; }

    public AnimationClip Scratch { get; }

    public AnimationClip Spooked { get; }

    public AnimationClip Meow { get; }

    public AnimationClip Get(PetState state)
    {
        return state switch
        {
            PetState.Idle => Idle,
            PetState.Walk => Walk,
            PetState.RunChase => RunChase,
            PetState.Pounce => Pounce,
            PetState.Sleep => Sleep,
            PetState.Groom => Groom,
            PetState.Scratch => Scratch,
            PetState.Spooked => Spooked,
            PetState.Meow => Meow,
            _ => Idle
        };
    }

    public void Dispose()
    {
        Idle.Dispose();
        Walk.Dispose();
        RunChase.Dispose();
        Pounce.Dispose();
        Sleep.Dispose();
        Groom.Dispose();
        Scratch.Dispose();
        Spooked.Dispose();
        Meow.Dispose();
    }
}
