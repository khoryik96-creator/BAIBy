"""The nine stamps of the passport, 100 x 100 each: one colour, like a rubber stamp."""

STAMPS = {
    'Park': ('#3F8A4F', '<path d="M50 72V52M50 60l9-7M36 53c-9 0-13-11-5-16 0-10 13-15 19-8 7-7 19-2 19 8 8 5 4 16-5 16Z"/>'),
    'Farm': ('#C24A5E', '<path d="M30 70V46l20-16 20 16v24ZM43 70V55h14v15M43 55l14 15M57 55 43 70M25 49l25-21 25 21"/>'),
    'Mountain': ('#3F78B8', '<path d="M22 68 44 32l12 19 7-10 16 27ZM36 45l5 5 4-5 4 5 2-3"/>'),
    'Pond': ('#B07A12', '<path d="M31 55c-4-2-4-7-2-9 3 3 7 3 11 3-1-3-2-4-2-8a10 10 0 0 1 20 0c0 4-2 6-2 8 7 3 11 6 11 12 0 7-8 10-18 10s-19-5-18-16ZM58 41c5-1 8 0 11 2-2 3-6 4-11 3'
                        'M44 57c5-3 11-2 14 1-3 5-10 6-14-1"/><circle cx="51" cy="40" r="1.5"/>'),
    'Seaside': ('#C2502E', '<path d="M26 47c2-14 13-20 24-20s22 6 24 20c-4-3-8-3-12 0-4-3-8-3-12 0-4-3-8-3-12 0-4-3-8-3-12 0ZM50 27v-4M50 47v18c0 8-10 8-10 1'
                           'M50 27c-6 6-9 13-9 20M50 27c6 6 9 13 9 20"/>'),
    'Island': ('#0F8379', '<path d="M49 71c-1-14 0-22 3-31M52 40c-7-7-17-6-21 2 7-2 14-2 21-2ZM52 40c6-8 17-7 21 1-7-2-14-2-21-1ZM52 40c-9 0-14 7-13 15 4-6 8-11 13-15Z'
                          'M52 40c8 0 13 7 12 15-3-6-7-11-12-15ZM30 71c12-5 28-5 40 0"/>'),
    'Wood': ('#7A4FB5', '<path d="M27 52c0-14 12-23 23-23s23 9 23 23c0 3-46 3-46 0ZM42 54c1 8 0 11-3 17h22c-3-6-4-9-3-17"/><circle cx="41" cy="42" r="3.5"/>'
                        '<circle cx="56" cy="38" r="3"/><circle cx="62" cy="46" r="2.5"/>'),
    'Castle': ('#A8437F', '<path d="M28 70V42h7v5h6v-5h6v5h6v-5h6v5h6v-5h7v28ZM44 70v-9c0-8 12-8 12 0v9M28 42v-8l-4-1 8-10 7 10-4 1v8M65 42v-8l-4-1 7-10 8 10-4 1v8"/>'),
    'Cave': ('#2F6FB0', '<path d="M50 70 40 60V42l10-14 10 14v18ZM50 28v42M40 42l10 5 10-5M40 60l-8 8-8-8V52l8-8 8 6M60 50l8-6 8 8v8l-8 8-8-8"/>'),
}


def stamp(place):
    color, drawing = STAMPS[place]
    return (f'<g fill="none" stroke="{color}" stroke-linejoin="round" stroke-linecap="round"><circle cx="50" cy="50" r="46" stroke-width="3.6"/>'
            f'<circle cx="50" cy="50" r="39.5" stroke-width="2" stroke-dasharray="1 5.2"/><g stroke-width="3.4">{drawing}</g></g>')
