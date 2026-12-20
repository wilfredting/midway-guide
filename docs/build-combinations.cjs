// node docs/build-combinations.cjs PATH_TO_DOWNLOADED_DC_BRAIN_ROWS > Source/Data/combinations.tsv
// One row per hero and souvenir set. A set includes runs with other souvenirs too.
// Restrict both groups to the same late checkpoint to limit survival bias.
const fs = require('node:fs')
const path = require('node:path')
const zlib = require('node:zlib')
const source = process.argv[2]
const seen = new Set()
const results = new Map()
const files = fs.readdirSync(source).filter(f => /^rows-\d+[-\w]*\.jsonl\.gz$/.test(f)).sort()
let eligible = 0
for (const file of files) {
  const text = zlib.gunzipSync(fs.readFileSync(path.join(source, file))).toString()
  for (const line of text.trim().split(/\r?\n/)) {
    if (!line.trim()) continue
    const match = JSON.parse(line)
    if (!match.match_id || seen.has(match.match_id) || !Number.isInteger(match.difficulty) ||
        match.difficulty < 4 || ![2, 3].includes(match.winner) || !(match.max_round >= 13)) continue
    seen.add(match.match_id)
    for (const player of match.players) {
      if (!/^npc_dota_hero_\w+$/.test(player.hero) || !player.final?.relics?.length) continue
      const relics = [...new Set(player.final.relics.map(x => x.relic?.match(/^item_dark_carnival_relic_(\w+)$/)?.[1]).filter(Boolean))].sort()
      if (!relics.length || relics.length > 8) continue
      eligible++
      for (let mask = 1; mask < (1 << relics.length); mask++) {
        const subset = relics.filter((_, i) => (mask & (1 << i)) !== 0)
        if (subset.length > 4) continue
        const key = player.hero + '\t' + subset.join(',')
        const row = results.get(key) || [0, 0]
        row[match.winner === 2 ? 0 : 1]++
        results.set(key, row)
      }
    }
  }
}
if (!eligible) throw new Error('No qualifying hero records')
console.log('# Tier 4+ | round 13+ | final souvenirs | wins | losses')
console.log('# batches ' + files[0] + ' to ' + files.at(-1) + ' | matches ' + seen.size)
for (const [key, counts] of [...results].sort(([a],[b]) => a < b ? -1 : a > b ? 1 : 0)) {
  console.log(key + '\t' + counts.join('\t'))
}
