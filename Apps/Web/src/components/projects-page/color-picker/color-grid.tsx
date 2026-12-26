import { hsvaToHex, toHsva, useColorPicker } from "@/components/ui/color-picker";

const hues = [0, 20, 40, 55, 90, 150, 180, 200, 225, 260, 285, 320];
const lightness = [18, 27, 36, 46, 56, 66, 76, 86, 94];

const hslHex = (h: number, s: number, l: number) => hsvaToHex(toHsva(`hsl(${h}, ${s}%, ${l}%)`));

const gridColors = [
  ...Array.from({ length: 12 }, (_, index) => hslHex(0, 0, Math.round(100 - index * (100 / 11)))),
  ...lightness.flatMap((l) => hues.map((h) => hslHex(h, l > 80 ? 90 : 95, l))),
];

export default function ColorGrid() {
  const { hex, update } = useColorPicker();

  return (
    <div
      role="group"
      aria-label="Cuadrícula de colores"
      className="grid h-full grid-cols-12 grid-rows-10 gap-0.5"
    >
      {gridColors.map((value, index) => (
        <button
          key={`${value}-${index}`}
          type="button"
          aria-label={value}
          aria-pressed={value === hex.slice(0, 7)}
          className="cursor-pointer rounded-[3px] outline-none hover:scale-110 focus-visible:z-10 focus-visible:ring-2 focus-visible:ring-ring aria-pressed:z-10 aria-pressed:scale-125 aria-pressed:shadow-md"
          style={{ backgroundColor: value }}
          onClick={() => {
            const { h, s, v } = toHsva(value);
            update({ h, s, v });
          }}
        />
      ))}
    </div>
  );
}
