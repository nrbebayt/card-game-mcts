using Godot;
using System;

public class LerpUtil {
    public static Vector3 Lerp(Vector3 from, Vector3 to, double weight) {
        return new Vector3(
            Mathf.Lerp(from.X, to.X, MathUtil.Clamp01(weight)),
            Mathf.Lerp(from.Y, to.Y, MathUtil.Clamp01(weight)),
            Mathf.Lerp(from.Z, to.Z, MathUtil.Clamp01(weight)));
    }
}
