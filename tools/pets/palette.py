"""Suggested PLACEHOLDER cat colours (sRGB) for the recolour pass.

Each breed coat maps to two targets: ``main`` for region R (coat base) and
``secondary`` for region G (markings), plus ``dark`` for the Calico dark-patch
overlay (recoloured on its own, see README "Contract"; equal to ``secondary`` for
coats without dark patches).  Breed names and coats follow
PetBreed / PetCoat and the cat entries in PetCatalog.CreateDefault.  The first
coat per breed is the breed default.  These are tuning suggestions written into
layout.json for whoever wires up PetPalette; they are not a contract.
"""

from __future__ import annotations

WHITE = (250, 247, 242)
BLACK = (84, 82, 98)        # a cool charcoal, not crushed black: the cel shadow step and the
                            # dark-brown outline both stay visible against it

COATS = {
    "DomesticShorthair": {
        "Ginger": ((240, 172, 110), (204, 120, 66)),
        "Gray": ((178, 180, 190), (120, 122, 134)),
        "Black": (BLACK, (40, 37, 46)),
        "Cream": ((246, 226, 196), (222, 186, 146)),
        "White": (WHITE, (226, 220, 212)),
    },
    "Tabby": {
        "Brown": ((206, 162, 118), (112, 78, 54)),
        "Ginger": ((240, 182, 126), (204, 124, 74)),
        "Silver": ((214, 216, 222), (102, 104, 116)),
    },
    "Tuxedo": {
        "Black": (BLACK, WHITE),
        "Gray": ((146, 148, 160), WHITE),
    },
    "Siamese": {
        "Seal": ((246, 232, 210), (112, 80, 62)),
        "Blue": ((240, 238, 236), (134, 142, 160)),
        "Lilac": ((246, 238, 236), (150, 128, 142)),
    },
    "Calico": {
        "Tricolor": (WHITE, (232, 146, 78), (72, 68, 80)),      # ginger + charcoal patches
        "Cream": (WHITE, (240, 198, 146), (168, 166, 176)),    # dilute: cream + light warm blue-grey
    },
    # Premium breeds: their own markings (cat.py STYLE / rosettes) and colours.
    "Ragdoll": {
        "Seal": ((248, 238, 222), (108, 78, 62)),
        "Blue": ((244, 242, 240), (130, 140, 160)),
        "Lilac": ((248, 242, 240), (156, 134, 146)),
    },
    "MaineCoon": {
        "Brown": ((198, 150, 104), (96, 64, 44)),
        "Silver": ((216, 218, 224), (96, 98, 110)),
        "Red": ((236, 162, 104), (190, 100, 56)),
    },
    "Bengal": {
        "Golden": ((238, 188, 110), (98, 62, 38)),
        "Silver": ((224, 226, 232), (64, 64, 76)),
        "Brown": ((204, 150, 98), (82, 52, 34)),
    },
    "BritishShorthair": {
        "Blue": ((150, 158, 176), (122, 128, 146)),
        "Cream": ((244, 222, 190), (220, 186, 146)),
        "Silver": ((214, 216, 222), (170, 172, 182)),
    },
    "RussianBlue": {
        "Blue": ((138, 150, 172), (112, 122, 144)),
    },
}

EYES = {
    "Amber": (228, 170, 66),
    "Green": (128, 176, 100),
    "Blue": (112, 170, 230),
    "Copper": (218, 130, 66),
    "Hazel": (170, 172, 84),
}

DEFAULT_EYES = {
    "DomesticShorthair": "Amber",
    "Tabby": "Green",
    "Tuxedo": "Amber",
    "Siamese": "Blue",
    "Calico": "Copper",
    "Ragdoll": "Blue",
    "MaineCoon": "Green",
    "Bengal": "Green",
    "BritishShorthair": "Copper",
    "RussianBlue": "Green",
}


# Eye colours a breed may use (default: all of EYES).  Siamese are always blue-eyed.
BREED_EYES = {
    "Siamese": ["Blue"],
    "Ragdoll": ["Blue"],
}

# Pet collar accents per outfit-accent name, where the baby outfit's accent would
# surprise a player: the baby "Midnight" outfit has a gold accent, but a "Midnight"
# collar should be a deep night blue.  Other names use the baby outfit accent.
COLLAR_ACCENTS = {
    "Midnight": (70, 86, 140),
}


def allowed_eyes(breed):
    return BREED_EYES.get(breed, list(EYES))


def coat_colors(breed, coat):
    """(main, secondary, dark) targets of one breed coat."""
    cols = COATS[breed][coat]
    return cols[0], cols[1], (cols[2] if len(cols) > 2 else cols[1])


def breed_entries():
    out = []
    for breed, coats in COATS.items():
        for coat, cols in coats.items():
            main, sec = cols[0], cols[1]
            dark = cols[2] if len(cols) > 2 else sec
            out.append({"breed": breed, "coat": coat, "main": list(main), "secondary": list(sec),
                        "dark": list(dark), "eyes": DEFAULT_EYES[breed], "allowedEyes": allowed_eyes(breed)})
    return out


def eye_entries():
    return [{"name": k, "color": list(v)} for k, v in EYES.items()]


def collar_entries():
    return [{"name": k, "color": list(v)} for k, v in COLLAR_ACCENTS.items()]


# ---------------------------------------------------------------- hamster (P2)
# Placeholder hamster colours per breed coat: ``main`` (region R, the back), ``secondary`` (region G, the light
# belly and muzzle, and the Roborovski's brow spots) and ``dark`` (the dorsal stripe of the dwarf breeds and the
# Panda's patches, recoloured on their own: see hamster.py).  Coats follow the hamster entries in
# PetCatalog.CreateDefault; the first coat per breed is its default.
HAMSTER_COATS = {
    "SyrianGolden": {
        "Golden": ((232, 170, 98), (250, 240, 222)),
        "Cream": ((244, 220, 182), (252, 246, 234)),
        "Brown": ((178, 124, 86), (246, 230, 210)),
    },
    "WinterWhite": {
        "White": ((240, 238, 236), (255, 253, 250), (156, 152, 158)),
        "Gray": ((168, 164, 168), (248, 246, 242), (88, 84, 90)),
        "Sable": ((162, 128, 100), (248, 240, 228), (98, 72, 56)),
    },
    "Roborovski": {
        "Tan": ((226, 188, 136), (252, 248, 242)),
        "White": ((246, 242, 236), (255, 253, 250)),
    },
    "TeddyBear": {
        "Golden": ((234, 182, 112), (252, 240, 222)),
        "Cream": ((246, 226, 192), (253, 247, 236)),
        "Chocolate": ((140, 96, 70), (236, 216, 196)),
    },
    "Panda": {
        "White": ((250, 247, 242), (250, 247, 242), (66, 62, 72)),
    },
    "Sapphire": {
        "Blue": ((168, 174, 196), (244, 244, 248), (96, 100, 124)),
        "Gray": ((184, 184, 188), (246, 246, 246), (104, 104, 110)),
    },
    "Campbells": {
        "Gray": ((166, 146, 124), (240, 232, 220), (86, 70, 58)),
        "Fawn": ((226, 190, 142), (250, 242, 228), (150, 110, 78)),
        "Black": ((88, 84, 98), (210, 204, 210), (46, 42, 52)),
    },
}

HAMSTER_EYES = {
    "Dark": (62, 40, 36),
    "Ruby": (150, 58, 74),
}

# Most hamsters have dark eyes; a few colours carry ruby ones.
HAMSTER_BREED_EYES = {
    "SyrianGolden": ["Dark", "Ruby"],
    "WinterWhite": ["Dark", "Ruby"],
    "Campbells": ["Dark", "Ruby"],
}


def hamster_allowed_eyes(breed):
    return HAMSTER_BREED_EYES.get(breed, ["Dark"])


def hamster_coat_colors(breed, coat):
    cols = HAMSTER_COATS[breed][coat]
    return cols[0], cols[1], (cols[2] if len(cols) > 2 else cols[1])


def hamster_entries():
    out = []
    for breed, coats in HAMSTER_COATS.items():
        for coat in coats:
            main, sec, dark = hamster_coat_colors(breed, coat)
            out.append({"breed": breed, "coat": coat, "main": list(main), "secondary": list(sec), "dark": list(dark),
                        "eyes": "Dark", "allowedEyes": hamster_allowed_eyes(breed)})
    return out


def hamster_eye_entries():
    return [{"name": k, "color": list(v)} for k, v in HAMSTER_EYES.items()]


# ---------------------------------------------------------------- dog (P3)
# Placeholder dog colours per breed coat: ``main`` (region R), ``secondary`` (region G: the light muzzle, bib and paw
# tips, the Husky's mask, the Shiba's urajiro, the Corgi's and Border Collie's blaze) and ``dark`` (the Beagle's saddle
# and the Dalmatian's spots, recoloured on their own: see dog.py).  Coats follow the dog entries in
# PetCatalog.CreateDefault; the first coat per breed is its default.  The Dachshund has no art yet (arriving soon).
DOG_COATS = {
    "MixedBreed": {
        "Tan": ((214, 160, 104), (250, 238, 218)),
        "Black": ((78, 70, 76), (236, 222, 204)),
        "Brown": ((156, 104, 72), (242, 224, 200)),
        "Cream": ((240, 220, 184), (253, 246, 232)),
        "White": ((246, 242, 236), (255, 253, 250)),
    },
    "Golden": {
        "Golden": ((232, 178, 96), (248, 222, 168)),
        "Cream": ((244, 222, 178), (252, 240, 214)),
        "Red": ((204, 122, 68), (238, 190, 140)),
    },
    "Beagle": {
        "Tricolor": ((210, 150, 90), (252, 248, 242), (64, 56, 58)),
        "Tan": ((220, 172, 116), (252, 248, 242), (176, 116, 72)),
    },
    "Shiba": {
        "Red": ((226, 138, 72), (252, 238, 214)),
        "Sable": ((190, 128, 80), (248, 232, 208)),
        "Cream": ((244, 226, 196), (254, 248, 238)),
        "Black": ((72, 64, 68), (238, 208, 162)),
    },
    "Corgi": {
        "Red": ((226, 140, 70), (254, 248, 240)),
        "Sable": ((194, 132, 84), (252, 246, 238)),
        "Tricolor": ((72, 64, 70), (254, 248, 240)),
    },
    "Poodle": {
        "White": ((248, 244, 238), (255, 252, 248)),
        "Black": ((68, 62, 68), (98, 90, 96)),
        "Chocolate": ((126, 84, 62), (156, 110, 84)),
        "Cream": ((246, 226, 190), (252, 238, 212)),
    },
    "Husky": {
        "Gray": ((150, 152, 164), (250, 250, 252)),
        "Black": ((72, 70, 78), (250, 250, 252)),
        "Red": ((196, 124, 84), (252, 246, 240)),
    },
    "Samoyed": {
        "White": ((250, 248, 244), (255, 255, 255)),
        "Cream": ((248, 232, 204), (255, 250, 240)),
    },
    "Pomeranian": {
        "Orange": ((236, 152, 74), (250, 214, 160)),
        "Cream": ((246, 226, 190), (253, 244, 226)),
        "Black": ((68, 62, 68), (118, 106, 110)),
    },
    "Dalmatian": {
        "White": ((250, 248, 244), (255, 253, 250), (60, 54, 58)),
    },
    "BorderCollie": {
        "Black": ((62, 58, 64), (252, 250, 246)),
        "Red": ((158, 94, 64), (252, 248, 240)),
        "Blue": ((122, 130, 144), (252, 250, 246)),
    },
}

DOG_EYES = {
    "Brown": (124, 80, 54),
    "Amber": (180, 122, 62),
    "Blue": (110, 160, 212),
}


def dog_allowed_eyes(breed):
    return ["Brown", "Blue"] if breed == "Husky" else ["Brown", "Amber"]


def dog_coat_colors(breed, coat):
    cols = DOG_COATS[breed][coat]
    return cols[0], cols[1], (cols[2] if len(cols) > 2 else cols[1])


def dog_entries():
    out = []
    for breed, coats in DOG_COATS.items():
        for coat in coats:
            main, sec, dark = dog_coat_colors(breed, coat)
            out.append({"breed": breed, "coat": coat, "main": list(main), "secondary": list(sec), "dark": list(dark),
                        "eyes": "Blue" if breed == "Husky" else "Brown", "allowedEyes": dog_allowed_eyes(breed)})
    return out


def dog_eye_entries():
    return [{"name": k, "color": list(v)} for k, v in DOG_EYES.items()]


# ---------------------------------------------------------------- fish (P4)
# Placeholder fish colours per breed coat: ``main`` (region R: the body), ``secondary`` (region G: the fins and the light
# belly, the Neon tetra's neon stripe, the Discus's wavy lines) and ``dark`` (the Angelfish's bars, the Koi's patches,
# the Clownfish's bands and the Neon tetra's red rear, recoloured on their own: see fish.py).  Coats follow the fish
# entries in PetCatalog.CreateDefault; the first coat per breed is its default.
FISH_COATS = {
    "Goldfish": {
        "Orange": ((246, 150, 70), (254, 214, 160)),
        "Red": ((232, 98, 76), (252, 190, 160)),
        "White": ((250, 246, 240), (252, 226, 200)),
        "Yellow": ((250, 204, 92), (254, 236, 178)),
    },
    "Guppy": {
        "Blue": ((206, 220, 232), (96, 152, 226)),
        "Orange": ((236, 226, 214), (246, 146, 74)),
        "Yellow": ((236, 232, 214), (246, 208, 84)),
        "Purple": ((226, 220, 236), (170, 124, 214)),
    },
    "Betta": {
        "Red": ((214, 72, 84), (240, 112, 116)),
        "Blue": ((72, 112, 204), (110, 156, 232)),
        "Purple": ((136, 92, 186), (180, 138, 222)),
        "White": ((248, 246, 244), (255, 250, 248)),
    },
    "NeonTetraSchool": {
        "Blue": ((226, 232, 238), (64, 176, 236), (232, 82, 86)),
        "Red": ((232, 230, 236), (80, 150, 232), (222, 70, 84)),
    },
    "Angelfish": {
        "Silver": ((232, 234, 238), (244, 244, 246), (70, 70, 82)),
        "Black": ((82, 80, 92), (118, 116, 130), (48, 46, 56)),
        "Golden": ((246, 210, 120), (252, 232, 180), (206, 150, 72)),
    },
    "Koi": {
        "White": ((250, 248, 244), (252, 244, 236), (232, 84, 64)),
        "Orange": ((246, 156, 72), (252, 220, 176), (252, 248, 242)),
        "Red": ((226, 84, 70), (248, 196, 176), (64, 60, 70)),
        "Black": ((74, 72, 84), (150, 146, 160), (246, 156, 72)),
    },
    "Clownfish": {
        "Orange": ((246, 132, 52), (250, 170, 96), (252, 250, 246)),
        "Black": ((70, 66, 76), (110, 104, 116), (252, 250, 246)),
    },
    "Discus": {
        "Blue": ((96, 168, 214), (54, 116, 186)),
        "Red": ((222, 96, 84), (246, 170, 108)),
        "Brown": ((180, 124, 82), (232, 176, 110)),
    },
}

FISH_EYES = {
    "Dark": (70, 74, 104),
    "Amber": (196, 142, 64),
    "Ruby": (192, 70, 82),
}


def fish_allowed_eyes(breed):
    return ["Dark", "Ruby"] if breed in ("NeonTetraSchool", "Betta") else ["Dark", "Amber"]


def fish_coat_colors(breed, coat):
    cols = FISH_COATS[breed][coat]
    return cols[0], cols[1], (cols[2] if len(cols) > 2 else cols[1])


def fish_entries():
    out = []
    for breed, coats in FISH_COATS.items():
        for coat in coats:
            main, sec, dark = fish_coat_colors(breed, coat)
            out.append({"breed": breed, "coat": coat, "main": list(main), "secondary": list(sec), "dark": list(dark),
                        "eyes": "Dark", "allowedEyes": fish_allowed_eyes(breed)})
    return out


def fish_eye_entries():
    return [{"name": k, "color": list(v)} for k, v in FISH_EYES.items()]


# ---------------------------------------------------------------- rabbit (P5)
# Placeholder rabbit colours per breed coat: ``main`` (region R), ``secondary`` (region G: the light whisker pads, chin,
# belly, soles and cotton tail, the Dutch's white blaze and front) and ``dark`` (the Harlequin's half face and bands,
# recoloured on their own: see rabbit.py).  Coats follow the rabbit entries in PetCatalog.CreateDefault; the first coat
# per breed is its default.
RABBIT_COATS = {
    "Dutch": {
        "Black": ((78, 72, 82), (252, 250, 246)),
        "Brown": ((156, 110, 78), (252, 250, 246)),
        "Gray": ((156, 158, 172), (252, 250, 246)),
        "Chocolate": ((122, 84, 66), (252, 250, 246)),
    },
    "NetherlandDwarf": {
        "White": ((250, 248, 244), (255, 253, 250)),
        "Black": ((80, 74, 84), (128, 120, 128)),
        "Fawn": ((236, 196, 140), (250, 234, 206)),
    },
    "HollandLop": {
        "Fawn": ((230, 186, 130), (250, 234, 208)),
        "Brown": ((166, 118, 84), (238, 216, 192)),
        "White": ((250, 248, 244), (255, 253, 250)),
    },
    "Lionhead": {
        "Cream": ((246, 228, 198), (253, 246, 234)),
        "Gray": ((168, 168, 180), (236, 236, 242)),
        "Brown": ((172, 124, 88), (240, 220, 196)),
    },
    "Angora": {
        "White": ((250, 248, 244), (255, 253, 250)),
        "Cream": ((248, 232, 206), (254, 248, 238)),
        "Gray": ((184, 184, 194), (240, 240, 244)),
    },
    "Rex": {
        "Chocolate": ((132, 90, 70), (182, 142, 116)),
        "Black": ((76, 70, 78), (122, 116, 122)),
        "Lilac": ((196, 178, 192), (234, 222, 230)),
    },
    "FlemishGiant": {
        "Gray": ((156, 156, 168), (228, 228, 234)),
        "Fawn": ((222, 180, 124), (248, 230, 200)),
        "Black": ((76, 72, 80), (124, 118, 124)),
    },
    "Harlequin": {
        "Tricolor": ((236, 164, 92), (252, 238, 214), (74, 68, 78)),
        "Fawn": ((232, 198, 150), (252, 242, 224), (154, 148, 168)),
    },
}

RABBIT_EYES = {
    "Dark": (90, 64, 62),
    "Brown": (140, 96, 66),
    "Blue": (112, 156, 210),
}


def rabbit_allowed_eyes(breed):
    return ["Dark", "Blue"] if breed in ("Dutch", "Angora", "NetherlandDwarf") else ["Dark", "Brown"]


def rabbit_coat_colors(breed, coat):
    cols = RABBIT_COATS[breed][coat]
    return cols[0], cols[1], (cols[2] if len(cols) > 2 else cols[1])


def rabbit_entries():
    out = []
    for breed, coats in RABBIT_COATS.items():
        for coat in coats:
            main, sec, dark = rabbit_coat_colors(breed, coat)
            out.append({"breed": breed, "coat": coat, "main": list(main), "secondary": list(sec), "dark": list(dark),
                        "eyes": "Dark", "allowedEyes": rabbit_allowed_eyes(breed)})
    return out


def rabbit_eye_entries():
    return [{"name": k, "color": list(v)} for k, v in RABBIT_EYES.items()]
