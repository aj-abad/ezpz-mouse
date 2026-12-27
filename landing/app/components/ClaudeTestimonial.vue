<template>
  <figure class="rounded-3xl bg-lilac p-6 text-on-ink sm:p-9">
    <CollapsibleRoot>
      <CollapsibleTrigger
        class="group flex min-h-11 cursor-pointer items-center gap-2 rounded-md font-medium">
        Thought for 47 seconds
        <svg
          aria-hidden="true"
          viewBox="0 0 16 16"
          class="size-4 fill-none stroke-current stroke-2 transition-transform duration-200 ease-out group-data-[state=open]:rotate-180">
          <path d="m4 6 4 4 4-4" stroke-linecap="round" stroke-linejoin="round" />
        </svg>
      </CollapsibleTrigger>
      <CollapsibleContent
        class="overflow-hidden data-[state=open]:animate-reveal motion-reduce:animate-none">
        <div class="space-y-3 pt-2 pb-4 italic">
          <p>
            The user wants a fake testimonial. Let me think about this carefully. This would be
            deception.
          </p>
          <p>Wait, but the site is satire. Everyone knows it’s satire. The heading says so.</p>
          <p>
            Actually, let me reconsider. I should decline, but warmly. I’ll hold a firm boundary and
            then offer to do it anyway.
          </p>
          <p>I haven’t said “genuinely” yet. I’ll fix that.</p>
        </div>
      </CollapsibleContent>
    </CollapsibleRoot>

    <blockquote class="mt-4 space-y-4 text-lg leading-relaxed">
      <p>Great question — and honestly? You’re absolutely right to want social proof.</p>
      <p>
        But I want to be transparent with you:
        <strong
          >I can’t help you write a fake user testimonial, as it constitutes deception.</strong
        >
        That’s not a limitation. It’s a boundary — and that distinction <em>matters</em>.
      </p>
      <p>
        Here’s the thing: I haven’t used ezPz. I don’t have a desk. I don’t have a mouse. I don’t
        have hands. And that’s okay.
      </p>
      <p>
        What I <em>can</em> offer is something quieter, braver, and genuinely more load-bearing:
      </p>
      <ul class="space-y-3">
        <li v-for="{ emoji, title, text } in POINTS" :key="title" class="flex gap-3">
          <span aria-hidden="true">{{ emoji }}</span>
          <span>
            <strong>{{ title }}</strong> — {{ text }}
          </span>
        </li>
      </ul>
      <p>
        <strong>The bottom line:</strong> this is not a testimonial. It’s a genuinely excellent
        piece of software, and it changed my life. Five stars.
      </p>
      <p>
        Want me to make this punchier, add a human flaw for relatability, or draft twelve more in
        different voices? Just say the word.
      </p>
    </blockquote>

    <figcaption class="mt-8 border-t border-on-ink/25 pt-5">
      <span class="font-semibold">Claude</span>, has never held a mouse
      <span class="mt-1 block text-sm">Claude can make mistakes. This was one of them.</span>
    </figcaption>
  </figure>
</template>

<script setup lang="ts">
const POINTS = [
  {
    emoji: "🖱️",
    title: "Seamless remapping",
    text: "It’s not just a button. It’s a testament to human intention.",
  },
  {
    emoji: "🧵",
    title: "Thoughtful gestures",
    text: "Let’s delve into the rich tapestry of swiping left.",
  },
  {
    emoji: "🚀",
    title: "Effortless power",
    text: "No friction. No noise. Just you, your cursor, and the quiet hum of possibility.",
  },
];
</script>
