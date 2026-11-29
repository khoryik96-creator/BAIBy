# Companion mind: connection, stickiness and an AI-powered pet

**Status: decided.** BAIby is for kids and families: the offline companion mind comes first (Phase 1), and an AI voice comes later, only behind the parental gate with consent. What makes a virtual companion feel alive and personal, what makes players come back, and how BAIby
can get there, first with an offline "companion mind" and then, optionally, an AI voice.

## What the research and the genre say

**Why people come back (habit loops).**

- **Trigger, action, variable reward, investment** (the "Hooked" loop). The trigger is a reason to open the app: a need
  timer, a reminder, curiosity. The action is a care tap. The reward should sometimes surprise: a trick, a gift, a new
  line. Investment is what you put in and would lose by leaving: the journal, the bond, a name you chose, a signed
  certificate.
- **Daily rhythm.** Animal Crossing, Neko Atsume, Pokémon Sleep and Finch all give a small reason to visit every day
  (a new visitor, a new goal) and a bigger one every week. Streaks work best when they forgive: Duolingo's streak freeze,
  and BAIby's care rhythm, which halves rather than resets.
- **Collection and progression.** Breeds, outfits, stickers, levels and a shop give a next goal at every scale: today,
  this week, this month.

**Why people feel attached (the part that matters most).**

- **Self-determination theory.** Attachment grows from **autonomy** (my choices matter: the name, the look, how I care),
  **competence** (I am getting good at this: perfect mini-games, tricks learned, milestones) and **relatedness** (it
  knows me, and I matter to it).
- **The pet must seem to know you.** Nintendogs learning its name, the Sims remembering relationships, and Finch's bird
  recalling what you wrote all show that remembering is the strongest signal of a mind. Being greeted by name, being
  remembered for something you did last week, and noticing a habit ("you always visit after school") each create a
  strong sense of being seen.
- **It needs its own inner life.** It should want things, have moods that are not just needs, show preferences and do
  things unprompted: bring you a gift, ask to play, dream. Tamagotchi's weakness was that it only asked. Neko Atsume's
  cats work because they come and go on their own terms.
- **It changes because of you.** Personality drifting with the way it is raised (BAIby's temperament axes already do
  this) makes the pet yours and nobody else's.
- **Shared history.** A journal, photos, a certificate, firsts and anniversaries are memories you can revisit, and they
  are the real reason people keep a virtual pet for years.

**What to avoid, especially with children.**

- **Guilt and loss aversion as levers.** No pets that "die" from neglect, no crying push notifications, and no paid
  streak repairs. BAIby already keeps consequences gentle and reversible.
- **Parasocial over-dependence.** Replika showed that an AI companion can become a substitute for people, and that
  sudden changes hurt users. A pet that points outward ("tell a grown-up", "go play outside") is healthier.
- **Children and AI.** Children's privacy laws (COPPA in the US, GDPR-K in Europe) and app store kids-category rules
  restrict sending what children type or say to cloud services. Any AI chat must be parent-gated with consent, filtered
  and logged nowhere. BAIby's Talk time already follows "never saved" and "tell a grown-up you trust".

## Proposal

### Phase 1: the companion mind (offline, no AI service, safe for every age)

A deterministic "mind" in Simulation, saved with each companion, that every screen can draw on:

1. **Memory.** A small, capped list of meaningful moments with a salience score: the first trick, the day it was sick
   and you helped, the outfit you chose, the feelings shared in Talk time (as a category only, never the words), the
   favourite toy, the carer's usual visit time. Memories fade unless revisited.
2. **Recall lines.** The pet brings memories up at the right moment. For example:
   - "Remember when I was poorly and you stayed? I feel brave now."
   - "It's been a week since my first High five!"
   - "You came at four, just like always."
3. **Wants and initiative.** Every few hours the pet forms a want from its personality and recent history: a game, a
   cuddle, the garden, a particular toy. Fulfilling a want gives extra Bond and a special reaction. It sometimes brings
   a **gift** (a leaf, a drawing, a pebble) that goes into a keepsake shelf.
4. **Moods beyond needs.** Curious, proud, sleepy, playful, homesick and excited, driven by events (a new toy, a long
   day apart, a milestone), not only by low meters. Shown in idle animation, bubbles and the Home card.
5. **Personality that grows.** The existing temperament axes (Security, Curiosity), plus Playful and Affectionate,
   shaped by how it is raised and shown in what it says and wants. Two Pips raised differently become different cats.
6. **Rituals.** A greeting that matches the time of day and how long you were away, a goodnight, weekly "our week"
   recap cards, and the gotcha day.
7. **Dreams.** While it sleeps, a dream bubble remixes real memories: "dreamed of the red ball and Biscuit".

Everything is local, works offline, is testable, and gives about 80% of the feeling of an AI companion with none of the
privacy risk.

### Phase 2: an AI voice (optional, parent-gated)

On top of the mind, a parent can switch on **AI chat** for children over the account's age threshold.

- **How it works:** the pet's reply comes from a language model (for example Claude). It receives the pet's personality,
  mood, needs and a few memory summaries, never the child's real name or identifiers, and answers in character, in
  short and warm lines.
- **Safety:**
  - A strict system prompt and an on-device filter before and after.
  - The existing "tell a grown-up you trust" safety net.
  - No storage of what is typed, and rate limits.
  - A parent switch, with nothing on by default.
  - A clear "I'm a pretend pet" honesty line when asked.
- **Cost:** a short reply with a small model costs a fraction of a cent. A daily cap (for example 20 chats) keeps it
  predictable and can be a premium perk.
- **Fallback:** offline or switched off, the pet uses the Phase 1 mind and the curated Talk time lines, so nothing breaks.
- **Later options:** voice (speech to text, and a pet "voice" made of sounds rather than human speech), and an on-device
  model when phones can run one well.

### Order of work

1. Memory and recall lines (the biggest "it knows me" win). **Built.**
2. Wants and gifts with a keepsake shelf. **Built** (the shelf lists the gifts on Growth).
3. Event moods and personality-driven lines. **Built** (Delighted, Proud and Playful moods; the rescue personality is kept and leans what the pet wants).
4. Rituals and dreams. **Built** (morning hello and goodnight, dreams while napping).
5. The AI voice behind the parental gate (needs a backend, privacy policy and store-age decisions).
