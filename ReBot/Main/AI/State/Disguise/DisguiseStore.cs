using System;
using Unity.Collections;

namespace ReBot.Main.AI.State.Disguise;

internal struct DisguiseStore() : IDisposable
{
    public bool IsDisguised;
    public bool CanChangeDisguise;
    public bool IsHeld;

    public NativeReference<bool> DisguiseRef = new(Allocator.Persistent);
    public NativeReference<bool> RevealRef = new(Allocator.Persistent);

    public void Dispose()
    {
        DisguiseRef.Dispose();
        RevealRef.Dispose();
    }
}
