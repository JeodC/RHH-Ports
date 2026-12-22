//
// Gamepad hint labels, added by the RetroHandhelds port.
// get_display_for_keycode() looks up each gamepad hint through rhh_glyph_index().
//

function rhh_glyph_index(keycode) {
    if environment_get_variable("RHH_SWAP_FACE_GLYPHS") != undefined {
        switch keycode {
            case gp_face1: return gp_input_to_index(gp_face2);
            case gp_face2: return gp_input_to_index(gp_face1);
            case gp_face3: return gp_input_to_index(gp_face4);
            case gp_face4: return gp_input_to_index(gp_face3);
        }
    }
    return gp_input_to_index(keycode);
}
