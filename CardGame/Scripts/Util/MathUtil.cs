using Godot;
using System;

public static class MathUtil {
    public static float Clamp01(double value) {
        return Mathf.Clamp((float)value, 0, 1);
    }
}