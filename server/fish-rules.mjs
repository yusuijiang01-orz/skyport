const prices = [3, 5, 8]
function check(ok) {
  if (!ok) throw Object.assign(new Error('鱼篓变化无法核对'), {status: 400})
}
function read(value) {
  check(value && typeof value === 'object' && !Array.isArray(value))
  check(Object.keys(value).every(k => k === 'fish' || k === 'lastCatchMs' || k === 'rodRank'))
  const {fish, lastCatchMs = 0, rodRank = 0} = value
  check(Array.isArray(fish) && fish.length === 3)
  for (const n of fish) check(Number.isInteger(n) && n >= 0 && n <= 9999)
  check(Number.isSafeInteger(lastCatchMs) && lastCatchMs >= 0)
  check(Number.isInteger(rodRank) && rodRank >= 0 && rodRank <= 2); return {fish, lastCatchMs, rodRank}
}

// Each Persist is one catch, one NPC sale, one recipe or an unrelated save.
// The caller owns save-version checks and the atomic wallet update.
export function validate(oldLife, newLife, nowMs) {
  const before = read(oldLife?.fishing ?? {fish:[0,0,0]})
  if (newLife?.fishing == null) {
    check(oldLife?.fishing == null)
    return 0
  }
  // Preserve upgrades if an older client omits the new optional field.
  if (!Object.hasOwn(newLife.fishing, 'rodRank') && before.rodRank > 0)
    newLife.fishing.rodRank = before.rodRank
  const after = read(newLife.fishing)
  const changes = after.fish.map((n,i) => n - before.fish[i])
  check(changes.reduce((sum,n) => sum + Math.abs(n), 0) <= 1)
  if (after.rodRank !== before.rodRank) {
    check(after.rodRank === before.rodRank + 1 && changes.every(n => n === 0))
    check(after.lastCatchMs === before.lastCatchMs)
    return -[12,30][before.rodRank]
  }
  if (changes.includes(1)) {
    check(Number.isSafeInteger(nowMs) && nowMs >= 0)
    check(after.lastCatchMs - before.lastCatchMs >= 4000)
    check(after.lastCatchMs >= nowMs - 30000 && after.lastCatchMs <= nowMs + 2000)
    return 0
  }
  check(after.lastCatchMs === before.lastCatchMs)
  const removed = changes.indexOf(-1)
  if (removed < 0) return 0
  // Workshop consumes the first available species. The host validates
  // the complete recipe, including other ingredients and dish sales.
  const cooked = (newLife.dishes ?? 0) - (oldLife.dishes ?? 0)
  if (cooked > 0) {
    check((cooked === 1 || cooked === 2) && removed === before.fish.findIndex(n => n > 0))
    return 0
  }
  return prices[removed]
}
