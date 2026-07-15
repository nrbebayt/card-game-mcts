shader_type spatial;
render_mode unshaded;

uniform sampler2D albedo_texture : source_color, filter_nearest;
uniform vec4 color_to_glow : source_color = vec4(0.0,0.0,0.0,1.0);
uniform bool enabled = false;

void fragment() {
	vec4 color = texture(albedo_texture, UV);
	
	if(enabled){
		
		float speed = 6.0;
		float sinus_curve = (sin(TIME * speed) + 1.0) * 0.5;
		vec3 yellow_tint = vec3(0.0, 1.0, 1.0);
		float edge = max(abs(UV.x - 0.5), abs(UV.y - 0.5)) * 2.0;
		float mask = smoothstep(0.76, 1.0, edge);
		
		if(color.rgb != vec3(0.0,0.0,0.0)){
			color.rgb = mix(color.rgb, yellow_tint, mask * sinus_curve *1.45);
		}
	}
	
	ALBEDO = color.rgb;
	ALPHA = color.a;
}

//void light() {
//	// Called for every pixel for every light affecting the material.
//	// Uncomment to replace the default light processing function with this one.
//}
