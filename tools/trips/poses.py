"""The side-view drawings a postcard can use, by name: their numbers in the dog and cat motion sheets (docs/pet-art-spec.md)."""

DOG = {name: i for i, name in enumerate((
    'Stride', 'Pass', 'Reverse', 'Lift', 'Stand', 'Sniff', 'Bow', 'Sit', 'Run', 'Gather', 'Leap', 'Paw', 'Lie', 'Sleep', 'Roll', 'Scratch',
    'Carry', 'Bound', 'Tuck', 'Return', 'Watch', 'TiltRight', 'TiltLeft', 'Beg', 'Yawn', 'Lick', 'Rub', 'Howl', 'Gnaw', 'Bite', 'ShakeLeft', 'ShakeRight'))}

# Only poses on the two small sheets: the actions (from 44) and the moments (from 53). A cat that simply sits uses its portrait.
CAT = {name: 44 + i for i, name in enumerate((
    'LiftHindPaw', 'ScratchUp', 'ScratchDown', 'CockPaw', 'Reach', 'Bat', 'Stretch', 'Yawn', 'Loaf',
    'Stalk', 'Crouch', 'Pounce', 'Catch', 'Sprint', 'Gather', 'LookBack', 'Twirl', 'RestOnSide', 'BellyUp', 'KneadUp', 'KneadDown', 'CheekRub',
    'LookUp', 'ReachHigh', 'CurlUp'))}
