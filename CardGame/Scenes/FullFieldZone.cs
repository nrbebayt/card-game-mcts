using Godot;
using System;
using System.Collections.Generic;

public partial class FullFieldZone : Area3D
{
    [Export] public GpuParticles3D _borderGlowSelectParticles;
    [Export] public Sprite3D _zoneBorder;
    [Export] public Sprite3D _hoveringRect;
    [Export] public Color _modulate = new Color(1,1,1,1);
    [Export] public int _index;

    public static FullFieldZone Instance;
    
    public override void _EnterTree(){
        Instance = this;
    }

    public static bool IsHovering(){
        return CardBattle.Instance.GetViewport().GetMousePosition().Y > 260 && CardBattle.Instance.GetViewport().GetMousePosition().Y < 860;
    }
}
