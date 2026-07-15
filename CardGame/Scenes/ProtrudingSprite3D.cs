using Godot;
using System;

[Tool]
public partial class ProtrudingSprite3D : Node3D
{
    [Export] public GpuParticles3D _creatureSprite3D;
    [Export] public Node3D _particleGroup;
    private Vector3 _particleGroupRotationDegrees;
    
    public override void _Process(double delta){
        if (Engine.IsEditorHint()){
            return;
        }

        GlobalRotationDegrees = new Vector3(0, 360, 0);
    }

    public new void Show(){
        base.Show();
        foreach (var particle in _particleGroup.GetChildren()){
            if (particle is GpuParticles3D gpuParticles3D){
                gpuParticles3D.Emitting = true;
                gpuParticles3D.Show();
            }
        }

        _creatureSprite3D.Emitting = true;
        _creatureSprite3D.Show();
    }
    
    public new void Hide(){
        base.Hide();
        foreach (var particle in _particleGroup.GetChildren()){
            if (particle is GpuParticles3D gpuParticles3D){
                gpuParticles3D.Emitting = false;
                gpuParticles3D.Hide();
            }
        }
        
        _creatureSprite3D.Emitting = false;
        _creatureSprite3D.Hide();
    }
}
