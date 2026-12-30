<template>
<svg viewBox="0 0 240 232" aria-hidden="true" class="spirit">
<defs>
 <radialGradient id="sun"><stop stop-color="#fdf5a2"/><stop offset="1" stop-color="#eeae50"/></radialGradient>
 <linearGradient id="cape" x2=".6" y2="1"><stop stop-color="#a7f0c8"/><stop offset=".46" stop-color="#399582"/><stop offset="1" stop-color="#153744"/></linearGradient>
 <radialGradient id="light"><stop stop-color="#ffdd72"/><stop offset="1" stop-color="#ffc442" stop-opacity="0"/></radialGradient>
 <path id="star" d="M0 -9 2 -2 8 0 2 2 0 9 -2 2 -8 0 -2 -2Z" fill="#ffe897"/>
</defs>
<circle cx="115" cy="112" r="89" stroke="#c7aa67" opacity=".65" fill="none"/>
<circle cx="115" cy="112" r="82" stroke="#ffe597" stroke-width="3" stroke-dasharray="1 8" fill="none"/>
<circle cx="115" cy="105" r="69" fill="url(#sun)"/>
<path fill="#b6744f" d="M47 118 77 85 102 110 153 73 184 109V149H47Z"/>
<path fill="#24595b" d="M0 108 37 136 66 113 140 150 195 98 240 131V220H0Z"/>
<path fill="#122c37" d="M0 128 22 153 15 153 32 105 45 149 39 149 53 178 160 182 204 143 195 143 214 92 231 142 223 142 240 169V232H0Z"/>
<path fill="#091923" d="M0 221 Q95 187 240 215V232H0Z"/>
<g fill="#081822" stroke="#1f3840" stroke-width="3"><path d="M81 181V211Q86 218 101 209L110 178M126 187V212Q151 223 149 208L144 176"/></g>
<path d="M73 128Q61 159 34 185Q97 214 174 188L149 124Z" fill="url(#cape)" stroke="#c7b462" stroke-width="2"/>
<path d="M113 143 86 197 56 191 89 147M114 143 138 195 159 191 141 148" fill="#133a43"/>
<path fill="url(#cape)" stroke="#e6c475" stroke-width="2" d="M58 120Q54 69 114 42Q170 67 170 119Q157 144 115 145Q71 143 58 120Z"/>
<path d="M70 119Q74 83 114 76Q156 84 158 119Q114 151 70 119" fill="#0a1b29" stroke="#215451" stroke-width="4"/>
<path v-if="face" :d="face[1]" :stroke="face[0]" transform="translate(79 79) scale(1.94 1.62)"
  fill="none" stroke-linecap="round" stroke-width="2.7" stroke-linejoin="round"/>
<g v-else fill="#fff5bc" style="filter:drop-shadow(0 0 5px #ffdd70)"><ellipse cx="98" cy="110" rx="4" ry="8"/><ellipse cx="130" cy="110" rx="4" ry="8"/></g>
<path d="M60 128Q106 146 166 127L147 152 102 160 74 149Z" fill="#b85c36" stroke="#ffbb60" stroke-width="2"/>
<use href="#star" x="114" y="62"/><use href="#star" x="114" y="150"/>
<path d="M166 211 182 113 173 94 190 81" stroke="#c49454" stroke-width="5" fill="none" stroke-linecap="round"/>
<circle cx="187" cy="111" r="39" fill="url(#light)" :opacity="energy / 5"/>
<path d="M187 86V96L197 110 187 128 177 110 187 96" fill="#ffef99" stroke="#db8b33" stroke-width="2"/>
<use href="#star" x="39" y="64"/><use href="#star" x="195" y="47"/><use href="#star" x="26" y="182"/>
</svg>
</template>
<script setup lang="ts">defineProps<{ energy: number; face?: string[] }>();</script>
