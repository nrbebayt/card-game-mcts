using Godot;
using System;

public partial class TargetLine : Path3D
{
    [Export] public CsgPolygon3D _csgPolygon;
    [Export] public GpuParticles3D _gpuParticles;
    [Export] public GpuParticles3D _explodeEffect;
    [Export] public AnimationPlayer _animationPlayer;
}
