shader_type spatial;
render_mode unshaded;
render_mode blend_add;
render_mode depth_test_disabled;

uniform vec4 color : source_color = vec4(1.0, 0.0, 0.0, 1.0);
uniform float speed = 2.0;
uniform float start_time = 0.0;
global uniform float time;

void vertex() {
	// Called for every vertex the material is visible on.
}

void fragment() {
	float timeOffset = 4.15;
	float uvPos = sin(UV.x*0.2 - (start_time + time + timeOffset) * speed*0.25)+0.0;

	float gradient = smoothstep(0.0, 1.0, uvPos*10.0);

	ALBEDO = color.rgb;
	ALPHA = color.a * gradient*0.7;
}