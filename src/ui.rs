//! Native Snake V2 renderer. Each drawing call borrows a double buffered HDC.
type H = isize;
#[repr(C)]
struct Pt(i32, i32);
#[link(name = "gdi32")]
extern "system" {
    fn SaveDC(dc: H) -> i32;
    fn RestoreDC(dc: H, id: i32) -> i32;
    fn SelectObject(dc: H, o: H) -> H;
    fn GetStockObject(i: i32) -> H;
    fn SetDCBrushColor(dc: H, c: u32) -> u32;
    fn SetDCPenColor(dc: H, c: u32) -> u32;
    fn SetBkMode(dc: H, m: i32) -> i32;
    fn RoundRect(dc: H, x: i32, y: i32, r: i32, b: i32, rx: i32, ry: i32) -> i32;
    fn Polygon(dc: H, pts: *const Pt, n: i32) -> i32;
}
fn bgr(c: u32) -> u32 {
    (c & 255) << 16 | c & 0xff00 | (c >> 16) & 255
}
fn mix(a: u32, b: u32, f: f32) -> u32 {
    let k = (f.clamp(0., 1.) * 256.) as u32;
    let blend = |n: u32| (((a >> n) & 255) * (256 - k) + ((b >> n) & 255) * k) >> 8;
    blend(16) << 16 | blend(8) << 8 | blend(0)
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
#[no_mangle]
pub extern "C" fn snake_particles(
    dc: H,
    scale: f32,
    width: f32,
    height: f32,
    time: f32,
    light: i32,
) {
    if dc == 0 || scale <= 0. || width <= 0. || height <= 0. {
        return;
    }
    let canvas = Canvas::new(dc, scale);
    let bg = if light != 0 { 0xe8f3ef } else { 0x0a0d0a };
    canvas.crystals(time, width, height, bg, 38);
}
