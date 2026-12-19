"""Render the retired synthetic cue for comparison, outside the game assets."""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 44100
COUNT = round(3.8 * RATE)
OUTPUT = Path(__file__).resolve().parents[1] / "reviews/Earthquake-synthetic.wav"


def band(rng, hz, q):
    """Unit RMS band-pass noise. Low Q gives a broad, non-tonal vibration."""
    angle = math.tau * hz / RATE
    alpha = math.sin(angle) / (2 * q)
    a = 2 * math.cos(angle) / (1 + alpha)
    b = (1 - alpha) / (1 + alpha)
    x1 = x2 = y1 = y2 = 0.
    data = []
    for _ in range(COUNT):
        x = rng.uniform(-1, 1)
        y = (x - x2) + a * y1 - b * y2
        data.append(y)
        x2, x1, y2, y1 = x1, x, y1, y
    rms = math.sqrt(sum(y * y for y in data) / COUNT)
    return [y / rms for y in data]


def render():
    rng = random.Random(501)
    # Successive surges couple first to the floor, then to loose objects.
    shocks = [(.14, .23), (.53, .62), (.86, 1.), (1.32, .56),
              (1.79, .86), (2.02, .64), (2.64, .48), (3.06, .23)]
    power = [0.] * COUNT
    for when, strength in shocks:
        for i in range(round(when * RATE), COUNT):
            t = i / RATE - when
            power[i] += strength * (1 - math.exp(-t * 38)) * math.exp(-t * 3.8)

    floor = [0.] * COUNT
    for hz, q, gain in [(39, 2, .16), (66, 1.5, .14), (108, 2.3, .087), (185, 1, .052)]:
        for i, sample in enumerate(band(rng, hz, q)):
            floor[i] += sample * gain * power[i]
    stereo = [floor.copy(), floor.copy()]
    for channel in stereo:
        for i, sample in enumerate(band(rng, 340, .8)):
            channel[i] += .034 * sample * power[i]

    def impact(when, gain, pan, modes, decay):
        # Damped resonances of the struck material, with a short contact transient.
        start = round(when * RATE)
        length = min(round(decay * 6 * RATE), COUNT - start)
        hit = [0.] * length
        for hz, weight in modes:
            step = math.tau * hz * rng.uniform(.97, 1.03) / RATE
            fade = math.exp(-rng.uniform(.85, 1.25) / (decay * RATE))
            a, b = 2 * fade * math.cos(step), fade * fade
            y1, y2 = 0., -math.sin(step) * weight
            for i in range(length):
                y1, y2 = a * y1 - b * y2, y1
                hit[i] += y1
        for i, value in enumerate(hit):
            attack = rng.uniform(-.24, .24) * math.exp(-i / (RATE * .002))
            value = gain * (value + attack) * min(1., i / 12)
            stereo[0][start + i] += value * (1 - pan)
            stereo[1][start + i] += value * (1 + pan)

    timber = [(86, .65), (142, .42), (319, .25), (603, .12)]
    frame = [(248, .64), (474, .38), (1083, .23), (1747, .13)]
    glass = [(1170, .53), (2095, .26), (3461, .19), (4910, .1)]
    for when, strength in shocks:
        impact(when + .045, strength * .32, -.18, timber, .087)
        for modes, pan, volume, decay in [(frame, .43, .24, .018), (glass, -.52, .12, .041)]:
            t = when + rng.uniform(.06, .15)
            gap = rng.uniform(.061, .104)
            for j in range(round(4 + strength * 5)):
                gain = volume * strength * .83 ** j * rng.uniform(.55, 1.15)
                impact(t, gain, pan, modes, decay)
                t += gap * rng.uniform(.7, 1.3)
                gap *= .88

    # Early reflections from the opposite wall and a short diffuse tail.
    for channel in stereo:
        dry = channel.copy()
        for delay, amount in [(.012, .22), (.021, -.15), (.038, .12), (.067, .08), (.109, -.05)]:
            offset = round(delay * rng.uniform(.93, 1.07) * RATE)
            for i in range(offset, COUNT):
                channel[i] += dry[i - offset] * amount
    return stereo


if __name__ == "__main__":
    channels = render()
    OUTPUT.parent.mkdir(exist_ok=True)
    with wave.open(str(OUTPUT), "wb") as audio:
        audio.setparams((2, 2, RATE, COUNT, "NONE", ""))
        pack = struct.Struct("<hh").pack
        frames = bytearray()
        for i, (left, right) in enumerate(zip(*channels)):
            fade = min(1., (COUNT - i - 1) / (.34 * RATE))
            frames.extend(pack(round(26400 * fade * math.tanh(left * 1.8)),
                               round(26400 * fade * math.tanh(right * 1.8))))
        audio.writeframes(frames)
