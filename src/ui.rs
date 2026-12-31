//! Native Snake V2 renderer. Each drawing call borrows a double buffered HDC.
type H = isize;
#[repr(C)]
struct Rect(i32, i32, i32, i32);
#[repr(C)]
struct Pt(i32, i32);
#[link(name = "gdi32")]
extern "system" {
    fn SaveDC(dc: H) -> i32;
    fn RestoreDC(dc: H, id: i32) -> i32;
    fn SelectObject(dc: H, o: H) -> H;
    fn DeleteObject(o: H) -> i32;
    fn GetStockObject(i: i32) -> H;
    fn SetDCBrushColor(dc: H, c: u32) -> u32;
    fn SetDCPenColor(dc: H, c: u32) -> u32;
    fn SetTextColor(dc: H, c: u32) -> u32;
    fn SetBkMode(dc: H, m: i32) -> i32;
    fn RoundRect(dc: H, x: i32, y: i32, r: i32, b: i32, rx: i32, ry: i32) -> i32;
    fn Polygon(dc: H, pts: *const Pt, n: i32) -> i32;
    fn CreateFontW(
        h: i32,
        w: i32,
        e: i32,
        o: i32,
        weight: i32,
        i: u32,
        u: u32,
        s: u32,
        c: u32,
        out: u32,
        clip: u32,
        q: u32,
        p: u32,
        name: *const u16,
    ) -> H;
}
#[link(name = "user32")]
extern "system" {
    fn DrawTextW(dc: H, s: *const u16, n: i32, r: *mut Rect, f: u32) -> i32;
    fn DrawIconEx(
        dc: H,
        x: i32,
        y: i32,
        icon: H,
        w: i32,
        h: i32,
        step: u32,
        brush: H,
        flags: u32,
    ) -> i32;
}
const GREEN: u32 = 0x69ff39;
const ITEMS: [(&str, &str); 7] = [
    ("General", "\u{e713}"),
    ("FPS overlay", "\u{e9d9}"),
    ("Screenshot", "\u{e722}"),
    ("Record movie", "\u{e714}"),
    ("Broadcast", "\u{e701}"),
    ("Media overlay", "\u{e8b9}"),
    ("Benchmark", "\u{e9d2}"),
];
fn bgr(c: u32) -> u32 {
    (c & 255) << 16 | c & 0xff00 | (c >> 16) & 255
}
fn mix(a: u32, b: u32, f: f32) -> u32 {
    let k = (f.clamp(0., 1.) * 256.) as u32;
    let blend = |n: u32| (((a >> n) & 255) * (256 - k) + ((b >> n) & 255) * k) >> 8;
    blend(16) << 16 | blend(8) << 8 | blend(0)
}
fn ease(t: f32) -> f32 {
    1. - (1. - t.clamp(0., 1.)).powi(3)
}
struct Canvas(H, f32, i32);
impl Drop for Canvas {
    fn drop(&mut self) {
        unsafe {
            RestoreDC(self.0, self.2);
        }
    }
}
impl Canvas {
    fn new(dc: H, s: f32) -> Self {
        unsafe {
            let saved = SaveDC(dc);
            SelectObject(dc, GetStockObject(18));
            SelectObject(dc, GetStockObject(19));
            SetBkMode(dc, 1);
            Self(dc, s, saved)
        }
    }
    fn px(&self, v: f32) -> i32 {
        (v * self.1).round() as i32
    }
    fn paint(&self, c: u32, b: u32) {
        unsafe {
            SetDCBrushColor(self.0, bgr(c));
            SetDCPenColor(self.0, bgr(b));
        }
    }
    fn rect(&self, x: f32, y: f32, w: f32, h: f32, r: f32, c: u32, b: u32) {
        self.paint(c, b);
        let d = self.px(r * 2.);
        unsafe {
            RoundRect(
                self.0,
                self.px(x),
                self.px(y),
                self.px(x + w),
                self.px(y + h),
                d,
                d,
            );
        }
    }
    fn text(&self, s: &str, x: f32, y: f32, w: f32, h: f32, size: f32, style: i32, c: u32) {
        let face = if style & 2 != 0 {
            "Segoe MDL2 Assets\0"
        } else {
            "Segoe UI\0"
        };
        let name: Vec<_> = face.encode_utf16().collect();
        let data: Vec<_> = s.encode_utf16().collect();
        let mut r = Rect(self.px(x), self.px(y), self.px(x + w), self.px(y + h));
        unsafe {
            let font = CreateFontW(
                -self.px(size),
                0,
                0,
                0,
                if style & 1 != 0 { 600 } else { 400 },
                0,
                0,
                0,
                1,
                0,
                0,
                5,
                0,
                name.as_ptr(),
            );
            let old = SelectObject(self.0, font);
            SetTextColor(self.0, bgr(c));
            DrawTextW(
                self.0,
                data.as_ptr(),
                data.len() as i32,
                &mut r,
                0x8824 | u32::from(style & 4 != 0),
            );
            SelectObject(self.0, old);
            DeleteObject(font);
        }
    }
    fn glow(&self, x: f32, y: f32, r: f32, bg: u32, col: u32, power: f32, steps: i32) {
        for i in (1..steps).rev() {
            let k = i as f32 / steps as f32;
            let c = mix(bg, col, power * (1. - k).powi(2));
            self.rect(x - k * r, y - k * r, 2. * r * k, 2. * r * k, r, c, c);
        }
    }
    fn crystals(&self, t: f32, w: f32, h: f32, bg: u32, n: u32) {
        if t < 0. {
            return;
        }
        let mut v = n;
        let mut rnd = || {
            v = v.wrapping_mul(1664525).wrapping_add(1013904223);
            (v >> 8) as f32 / 16777216.
        };
        for _ in 0..n {
            let z = rnd();
            let phase = rnd() * 6.28;
            let x = w * rnd() + 6. * (phase + t * 0.47).sin();
            let y = ((h + 44.) * rnd() + t * (7. + 14. * z)) % (h + 44.) - 22.;
            let power = (0.15 + 0.5 * z) * (0.78 + 0.22 * (phase + t * 1.6).sin());
            let r = 1.2 + 5.6 * z * z;
            let spin = phase + t * 0.86;
            let a = spin.sin() * 0.36;
            let b = 0.46 + spin.cos() * 0.15;
            self.glow(x, y, r * 3.4, bg, 0x68ff30, power * 0.24, 7);
            let pts = [
                (0., -1.),
                (-b, -0.08),
                (0., 1.),
                (b, 0.08),
                (spin.sin() * 0.24, 0.06),
            ];
            for (i, tint) in [0xe4ffb8, 0x56c628, 0x236410, 0x89ff4b]
                .into_iter()
                .enumerate()
            {
                let p = [i, (i + 1) % 4, 4].map(|j| {
                    let (u, v) = pts[j];
                    Pt(self.px(x + r * (u - v * a)), self.px(y + r * (v + u * a)))
                });
                let c = mix(bg, tint, power);
                self.paint(c, c);
                unsafe {
                    Polygon(self.0, p.as_ptr(), 3);
                }
            }
        }
    }
}
const FIRST: f32 = 102.;
const PITCH: f32 = 43.;
#[no_mangle]
pub extern "C" fn snake_hit(y: f32) -> i32 {
    let row = ((y - FIRST) / PITCH).floor() as i32;
    if (0..7).contains(&row) && (y - FIRST) % PITCH < 38. {
        row
    } else {
        -1
    }
}
#[no_mangle]
pub extern "C" fn snake_scene(
    dc: H,
    s: f32,
    area: i32,
    icon: H,
    t: f32,
    selected: i32,
    prev: i32,
    hover: i32,
    age: f32,
    over: f32,
    light: i32,
    running: i32,
) {
    if dc == 0 || !(0..7).contains(&selected) {
        return;
    }
    let g = Canvas::new(dc, s);
    let light = light != 0;
    let bg = if light { 0xe8f3ef } else { 0x090a09 };
    let fg = if light { 0x11281e } else { 0xeef9f6 };
    let muted = if light { 0x426b5d } else { 0x92988e };
    let accent = if light { 0x117243 } else { GREEN };
    let k = ease(age / 0.26);
    let pulse = 0.5 + 0.5 * (t * 2.1).sin();
    if area == 1 {
        let base = if light { 0xf4faf8 } else { 0x040504 };
        g.rect(0., 0., 502., 56., 0., base, base);
        g.crystals(t, 502., 56., base, 20);
        g.text(
            ITEMS[selected as usize].0,
            40. + (1. - k) * 12.,
            4.,
            260.,
            48.,
            20.,
            1,
            fg,
        );
        let state = if running == 2 {
            "ON AIR"
        } else if running == 1 {
            "RECORDING"
        } else {
            "READY"
        };
        let c = if running == 0 { accent } else { 0xff626f };
        let pos = if running == 1 { 295. } else { 322. };
        g.glow(pos, 28., 13., base, c, 0.26 + pulse * 0.35, 10);
        g.rect(pos - 3., 25., 6., 6., 3., c, c);
        g.text(state, pos + 10., 13., 89., 30., 9., 1, c);
        return;
    }
    g.rect(0., 0., 194., 607., 0., bg, bg);
    g.glow(41., 38., 54., bg, 0x6eff37, 0.17 + pulse * 0.09, 22);
    g.crystals(t, 194., 607., bg, 51);
    let y = g.px(16. + (t * 1.6).sin() * 1.45);
    unsafe {
        DrawIconEx(dc, g.px(18.), y, icon, g.px(45.), g.px(45.), 0, 0, 3);
    }
    g.text("Snake", 70., 12., 77., 44., 23., 1, fg);
    g.rect(
        139.,
        25.,
        29.,
        19.,
        6.,
        mix(bg, accent, 0.1),
        mix(bg, accent, 0.24),
    );
    g.text("V2", 139., 25., 29., 19., 9., 5, accent);
    g.text("CONTROLS", 24., 74., 126., 20., 8.5, 1, muted);
    let active = if light { 0xc8f2d3 } else { 0x142710 };
    if (0..7).contains(&hover) && hover != selected {
        let c = mix(bg, muted, 0.07 + 0.08 * ease(over / 0.16));
        g.rect(12., FIRST + PITCH * hover as f32, 170., 38., 8., c, c);
    }
    let y = FIRST + PITCH * (prev as f32 + (selected - prev) as f32 * k);
    for i in (1..=5).rev() {
        let d = i as f32;
        let c = mix(bg, accent, 0.14 * (1. - d / 6.));
        g.rect(12. - d, y - d, 170. + d * 2., 38. + d * 2., 8. + d, c, c);
    }
    g.rect(
        12.,
        y,
        170.,
        38.,
        8.,
        active,
        mix(active, accent, 0.21 + pulse * 0.09),
    );
    g.rect(12., y + 9., 2.5, 20., 1., accent, accent);
    for (i, (label, glyph)) in ITEMS.iter().enumerate() {
        let y = FIRST + PITCH * i as f32;
        let current = i as i32 == selected;
        let offset = if hover == i as i32 {
            ease(over / 0.16) * 2.5
        } else {
            0.
        };
        let c = if current {
            accent
        } else if i as i32 == hover {
            fg
        } else {
            muted
        };
        g.text(glyph, 22. + offset, y, 27., 38., 14., 6, c);
        g.text(
            label,
            55. + offset,
            y,
            126.,
            38.,
            11.8,
            current as i32,
            if current { accent } else { fg },
        );
    }
    let edge = mix(bg, muted, 0.16);
    g.rect(22., 427., 150., 1., 0., edge, edge);
    g.text("SESSION", 24., 437., 120., 23., 8.5, 1, muted);
}
#[no_mangle]
pub extern "C" fn snake_widget(
    dc: H,
    s: f32,
    width: i32,
    height: i32,
    kind: i32,
    flags: i32,
    hover: f32,
    background: u32,
) {
    let g = Canvas::new(dc, s);
    let w = width as f32 / s;
    let h = height as f32 / s;
    let light = flags & 1 != 0;
    let on = flags & 2 != 0;
    let focused = flags & 4 != 0;
    let line = if light { 0xc2d7cc } else { 0x30342f };
    let accent = if light { 0x188747 } else { GREEN };
    let field = if light { 0xffffff } else { 0x191b19 };
    let edge = if focused {
        accent
    } else {
        mix(line, accent, hover * 0.66)
    };
    g.rect(0., 0., w, h, 0., background, background);
    match kind {
        0 | 1 => {
            let fill = if kind == 1 {
                mix(GREEN, 0xc0ff94, hover)
            } else {
                mix(field, accent, 0.10 * hover)
            };
            let b = if kind == 1 { fill } else { edge };
            g.rect(0., 0., w, h, 5., fill, b);
        }
        2 => {
            let y = (h - 11.) / 2.;
            let fill = if on { accent } else { mix(field, line, 0.55) };
            g.rect(0., y, 19., 11., 6., fill, if on { fill } else { edge });
            let c = if on && !light { 0x113321 } else { 0xffffff };
            g.rect(if on { 9.5 } else { 1.5 }, y + 1.5, 8., 8., 4., c, c);
        }
        3 => g.rect(
            0.,
            9.,
            w,
            h - 9.,
            8.,
            background,
            mix(background, line, 0.57),
        ),
        4 => {
            g.rect(0., 0., w, h, 4., field, edge);
            g.text(
                "\u{e70d}",
                w - 16.,
                0.,
                15.,
                h,
                8.,
                6,
                if light { 0x040504 } else { 0xeef9f6 },
            );
        }
        _ => (),
    }
}
