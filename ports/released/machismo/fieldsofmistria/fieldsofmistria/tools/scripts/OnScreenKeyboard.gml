//
// On-screen keyboard for the text input popup, added by the RetroHandhelds
// port. text_input_popup_configuration() calls rhh_osk_attach() just before
// the popup spawns.
//

#macro RHH_OSK_COLUMNS 10
#macro RHH_OSK_GAP 6

function rhh_osk_pages() {
    return [
        "1234567890qwertyuiopasdfghjkl'zxcvbnm,.?",
        "!@#$%^&*()QWERTYUIOPASDFGHJKL\"ZXCVBNM-_!",
        "àáâäãåæçèéêëìíîïñòóôõöøœùúûüýÿßÀÉÑÖÜ¿¡+=",
    ];
}

function rhh_osk_attach(popup, starting_text) {
    if !ON_GAMEPAD || ON_CONSOLE || steam_on_deck() || steam_in_big_picture_mode() {
        return;
    }

    var width = RHH_OSK_COLUMNS * 23 + 26;

    popup.use_pilot(true);
    popup.rhh_osk_page = 0;
    popup.rhh_osk_labels = [];

    popup.backplate.set_width(width);
    var top = RHH_OSK_GAP;
    if popup.header != undefined {
        popup.header.set_width(width - 30);
        top = popup.header.get_y() + popup.header.get_height() + RHH_OSK_GAP;
    }

    var plate = popup.name_input.parent;
    plate.set_align(Align.Center, Align.TopIn).set_y(top);
    top += plate.get_height() + RHH_OSK_GAP;

    var keys = List();
    var page = rhh_osk_pages()[0];
    for (var i = 1; i <= string_length(page); i++) {
        keys.push(string_char_at(page, i));
    }
    var layout = new GridLayout(keys, popup.pilot, RHH_OSK_COLUMNS);
    var grid_size = layout.container_size();
    var grid = ANCHOR.positional(popup.backplate)
        .set_size(grid_size)
        .set_align(Align.Center, Align.TopIn)
        .set_y(top)
    top += grid_size.y + RHH_OSK_GAP;

    while layout.has_next() {
        var next = layout.next(grid);
        var label = ANCHOR.text(next.square)
            .set_align(Align.Center, Align.Middle)
            .set_z(next.icon.get_z())
            .set_lut(COMMON_LUT, CommonLutIndex.Dark)
            .set_text(next.asset)
        array_push(popup.rhh_osk_labels, label);
        next.square.set_tap_callback(function(popup, label) {
            rhh_osk_type(popup, label.get_text());
        }, [popup, label]);
    }

    var row = ANCHOR.positional(popup.backplate)
        .set_size(grid_size.x, COMMON_BUTTON_HEIGHT)
        .set_align(Align.Center, Align.TopIn)
        .set_y(top)
    top += COMMON_BUTTON_HEIGHT;

    var shift = rhh_osk_button(popup, row, 0, 36, InputId.MenuTabLeft, function(popup) {
        rhh_osk_show_page(popup, 1);
    });
    rhh_osk_key_icon(shift, vk_shift);

    var accents = rhh_osk_button(popup, row, 37, 36, InputId.MenuTabRight, function(popup) {
        rhh_osk_show_page(popup, 2);
    });
    ANCHOR.text(accents)
        .set_align(Align.Center, Align.Middle)
        .set_z(accents.get_z() - 5)
        .set_lut(COMMON_LUT, CommonLutIndex.Dark)
        .set_text("àÀ")

    var space = rhh_osk_button(popup, row, 74, 110, InputId.SecondaryInteract, function(popup) {
        rhh_osk_type(popup, " ");
    });
    rhh_osk_key_icon(space, vk_space);

    var erase = rhh_osk_button(popup, row, 185, 45, InputId.PickUpOne, function(popup) {
        rhh_osk_erase(popup);
    });
    rhh_osk_key_icon(erase, vk_backspace);

    grid.set_think_callback(function(popup, starting_text) {
        if !popup.close_requested && INPUT.take_press(InputId.MenuBack) {
            popup.name_input.set_text(starting_text);
            popup.close();
        }
    }, [popup, starting_text]);

    popup.backplate.set_height(top + RHH_OSK_GAP + COMMON_BUTTON_HEIGHT + 10);
}

function rhh_osk_button(popup, parent, x, width, input_id, callback) {
    return ANCHOR.nine_slice(parent)
        .set_sprites_from_key("spr_ui_button")
        .set_size(width, COMMON_BUTTON_HEIGHT)
        .set_xy(x, 0)
        .add_hover_outline()
        .add_to_pilot(popup.pilot)
        .set_tap_callback(callback, [popup])
        .add_glyph(input_id)
}

function rhh_osk_key_icon(button, keycode) {
    ANCHOR.sprite(button, button.get_z() - 5)
        .set_align(Align.Center, Align.Middle)
        .set_sprite(big_keyboard_keys_sprite())
        .set_index(array_index(KEYBOARD_INPUTS, keycode) + 1)
}

function rhh_osk_type(popup, str) {
    var node = popup.name_input;
    var text = node.get_text() + str;
    if node.max_width != undefined {
        if string_width_font(text, node.font) > node.max_width {
            return;
        }
    } else if node.max_characters != undefined && string_length(text) > node.max_characters {
        return;
    }
    node.set_text(text);
    node.cursor_timer = TEXT_CURSOR_BLINK_INTERVAL;
}

function rhh_osk_erase(popup) {
    var node = popup.name_input;
    var text = node.get_text();
    if string_length(text) > 0 {
        node.set_text(string_copy(text, 1, string_length(text) - 1));
        node.cursor_timer = TEXT_CURSOR_BLINK_INTERVAL;
    }
}

function rhh_osk_show_page(popup, page) {
    popup.rhh_osk_page = popup.rhh_osk_page == page ? 0 : page;
    var keys = rhh_osk_pages()[popup.rhh_osk_page];
    for (var i = 0; i < array_length(popup.rhh_osk_labels); i++) {
        popup.rhh_osk_labels[i].set_text(string_char_at(keys, i + 1));
    }
}
