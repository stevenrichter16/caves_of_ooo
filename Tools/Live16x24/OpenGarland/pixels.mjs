// Native pixels. Artwork is measured up from the bottom of its frame.
import { crc32, deflateSync } from 'node:zlib'
import { writeFileSync } from 'node:fs'

export const { sin, cos, PI, abs, min, max, round, sqrt, hypot } = Math
export const unit = t => min(1, max(0, t))
export const mix = (a, b, t) => a + t * (b - a)
export const point = (a, b, t) => [mix(a[0], b[0], t), mix(a[1], b[1], t)]
export function ease(t, from = 0, to = 1) {
  let k = unit((t - from) / (to - from))
  return k * k * (3 - 2 * k)
}
export const beat = (t, a, b, c, d) => ease(t, a, b) * (1 - ease(t, c, d))

export const ink = 0x201222, gold = 0xf5b634, butter = 0xffea96, shell = 0xfff1cd
export const plum = 0x501933, red = 0xd52841, poppy = 0xff5740
export const moss = 0x35725a, leaf = 0xaac94e

const width = 48 * 12, height = 40 * 40 + 24
const png = Buffer.alloc((width * 4 + 1) * height)
let left, bottom, w, h
export function frame(x, y, width, height) {
  left = x; bottom = y + height - 1; w = width; h = height
}
export function dot(x, y, color, opacity = 255) {
  x = round(x); y = round(y)
  if (x < 0 || x >= w || y < 0 || y >= h) return
  const at = (width * 4 + 1) * (bottom - y) + (left + x) * 4 + 1
  png.writeUInt32BE(color * 256 + opacity, at)
}
export function box(x, y, width, height, color) {
  for (let i = 0; i < width; i++) for (let j = 0; j < height; j++) dot(x + i, y + j, color)
}
export function oval(x, y, a, b, color, opacity = 255) {
  for (let i = -Math.floor(a); i <= a; i++) for (let j = -Math.floor(b); j <= b; j++)
    if (i * i / (a * a) + j * j / (b * b) <= 1) dot(x + i, y + j, color, opacity)
}
export function stroke(a, b, color, radius = 0) {
  let n = max(1, Math.ceil(max(abs(b[0] - a[0]), abs(b[1] - a[1]))))
  for (let i = 0; i <= n; i++) {
    let [x, y] = point(a, b, i / n)
    if (radius) oval(x, y, radius, radius, color)
    else dot(x, y, color)
  }
}
export function path(points, color, radius = 0) {
  for (let j = 1; j < points.length; j++) stroke(points[j-1], points[j], color, radius)
}
export function curve(a, control, b, color, radius = 0) {
  let prev = a
  for (let i = 1; i <= 16; i++) {
    const t = i / 16
    let next = point(point(a, control, t), point(control, b, t), t)
    stroke(prev, next, color, radius)
    prev = next
  }
}
export function flower(x, y, bright = false) {
  oval(x, y, 2.2, 2.2, bright ? 0x803351 : plum)
  for (let [i, j] of [[0,1],[-1,0],[1,0],[0,-1]]) dot(x+i, y+j, bright ? shell : poppy)
  dot(x, y, butter)
}
function chunk(type, data) {
  let result = Buffer.alloc(data.length + 12)
  result.writeUInt32BE(data.length)
  result.write(type, 4)
  result.set(data, 8)
  result.writeUInt32BE(crc32(result.subarray(4, -4)), data.length + 8)
  return result
}
export function save(file, top = 0, rows = height) {
  const head = Buffer.alloc(13)
  head.writeUInt32BE(width)
  head.writeUInt32BE(rows, 4)
  const stride = width * 4 + 1
  const data = png.subarray(top * stride, (top + rows) * stride)
  head[8] = 8
  head[9] = 6
  writeFileSync(file, Buffer.concat([
    Buffer.from('89504e470d0a1a0a', 'hex'),
    chunk('IHDR', head), chunk('IDAT', deflateSync(data, { level: 9 })), chunk('IEND', Buffer.alloc(0))
  ]))
}
