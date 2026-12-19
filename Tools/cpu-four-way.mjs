// Headless approximation of T-card's advanced rules and CPU strategy weights.
// Run from the repository root with: node Tools/cpu-four-way.mjs
import fs from 'node:fs';

const cards = JSON.parse(fs.readFileSync('TCardCards.json', 'utf8').replace(/^\uFEFF/, '')).cards;
const config = JSON.parse(fs.readFileSync('Assets/Resources/AI/TCardAIConfig.json', 'utf8').replace(/^\uFEFF/, ''));
const weights = Object.fromEntries(config.rankWeights.map(x => [x.rank, x.value]));
const modes = ['Aggressive', 'Cautious', 'Balanced', 'Expert'];
const pairsPerMatchup = Number(process.argv[2] ?? 25);
if (!Number.isSafeInteger(pairsPerMatchup) || pairsPerMatchup < 1) throw new Error('Expected a positive pair count');
const resultPath = process.argv[3] ?? 'Tools/cpu-four-way-results.json';
const profiles = {
  Aggressive: { attack: 2.5, defense: .55, material: .8 },
  Cautious: { attack: .6, defense: 2.5, material: 1.5 },
  Balanced: { attack: 1, defense: 1, material: 1 },
  Expert: { attack: 1.35, defense: 1.35, material: 1.15 }
};
const has = (c, e) => c.effects.includes(e);
const spell = c => has(c, 'DestroyOneEnemyBattle') || has(c, 'TapAllEnemyBattle');
const canAttack = c => !has(c, 'CannotAttack') && !spell(c);
const value = c => {
  const rank = c.cardName === 'Joker' ? 'Joker' : c.cardName.split('_').at(-1).replace('Jack', 'J');
  return (weights[rank] ?? c.power * 100) + 450 * has(c, 'DoubleWallBreak') +
    400 * has(c, 'DestroyOneEnemyBattle') + 350 * has(c, 'TapAllEnemyBattle') +
    400 * has(c, 'RecoverWall') + 700 * has(c, 'JokerExtraTurn');
};
function rng(seed) {
  let x = seed >>> 0;
  return () => { x = (Math.imul(x, 1664525) + 1013904223) >>> 0; return x / 4294967296; };
}
function shuffled(random) {
  const d = [...cards];
  for (let i = d.length - 1; i > 0; i--) {
    const j = Math.floor(random() * (i + 1)); [d[i], d[j]] = [d[j], d[i]];
  }
  return d;
}
function special(a, b) {
  if (a.power === 11 && b.power === 11 && a.suit !== 'Joker' && b.suit !== 'Joker') return false;
  return (has(a, 'BreakableJoker') && b.suit === 'Joker') ||
    (has(a, 'BreakableFace') && (b.power >= 11 || b.suit === 'Joker')) ||
    (has(a, 'BreakableJack') && b.power === 11 && b.suit !== 'Joker');
}
function outcome(a, b) {
  if (special(a, b)) return 1;
  if (special(b, a)) return -1;
  const beats = { Spade: 'Heart', Heart: 'Club', Club: 'Diamond', Diamond: 'Spade' };
  return Math.sign(a.power + 2 * (beats[a.suit] === b.suit) -
    b.power - 2 * (beats[b.suit] === a.suit));
}
const unit = (c, sick = true) => ({ c, sick, tap: false });
const ready = u => !u.tap && !u.sick && canAttack(u.c);
const guard = u => !u.tap && has(u.c, 'BlockOnly');
const breaks = u => has(u.c, 'DoubleWallBreak') ? 2 : 1;
const clone = s => ({ ...s, field: s.field.map(u => ({ ...u })), hand: [...s.hand] });
function player(deck, mode) {
  return { deck, mode, hand: deck.splice(0, 5), walls: deck.splice(0, 5), field: [],
    mana: 0, available: 0, raises: 2, recoveries: 4, extra: false,
    stats: { turns: 0, summons: 0, wallAttacks: 0, unitAttacks: 0, blocks: 0, reverses: 0 } };
}
function draw(p) { if (p.deck.length && p.hand.length < 10) p.hand.push(p.deck.shift()); }
function addWall(p) {
  if (p.walls.length < 9 && p.recoveries > 0 && p.deck.length) {
    p.walls.push(p.deck.shift()); p.recoveries--;
  }
}
function canRaise(c, u) {
  return has(c, 'SpecialSummonK') && [7, 8, 10].includes(u.c.power);
}
// This is a board evaluation, not the Unity minimax search.
function pressure(a, b) {
  const attackers = a.field.filter(ready);
  const blockers = b.field.filter(guard);
  let total = attackers.reduce((n, u) => n + breaks(u), 0);
  let stopped = blockers.length;
  for (const g of blockers) {
    if (attackers.some(u => outcome(u.c, g.c) <= 0)) total -= .25;
  }
  total = Math.max(0, total - stopped);
  // A separate attack is required after the last wall breaks. Double breaks
  // cannot themselves finish the opponent.
  const remaining = attackers.map(breaks).sort((x, y) => y - x).slice(stopped);
  if (remaining.length && remaining.reduce((x, y) => x + y, 0) -
      Math.min(...remaining) >= b.walls.length) return 1000000;
  return total * 1050;
}
function score(a, b) {
  const w = profiles[a.mode], p = pressure(a, b);
  if (p >= 900000) return 10000000;
  const danger = pressure({ ...b, field: b.field.map(u => ({ ...u, tap: false, sick: false })) }, a);
  if (danger >= 900000) return -2000000;
  let n = p * 1.3 * w.attack - danger * .9 * w.defense + a.walls.length * 700 * w.defense;
  if (a.mode === 'Expert' && pressure({ ...a, field: a.field.map(u => ({ ...u, tap: false, sick: false })) }, b) >= 900000)
    n += 4500;
  n += a.field.reduce((v, u) => v + value(u.c) * .6 * w.material +
    (canAttack(u.c) ? 600 * w.attack : 0) + (guard(u) ? 450 * w.defense : 0), 0);
  n -= b.field.reduce((v, u) => v + value(u.c) * .65 * w.material +
    (guard(u) ? 350 * w.defense : 0), 0);
  if (a.extra) n += 2500 + p * .5;
  return n;
}
function jokerClear(a, b, source) {
  const cleared = { ...a, field: [source] }, empty = { ...b, field: [] };
  return score(cleared, empty) >= score({ ...a, extra: true }, b);
}
function applySummon(a, b, hi, basis = -1, target = -1, reverse = false, preview = false) {
  const x = clone(a), y = clone(b), c = reverse ? hi : x.hand[hi];
  if (!reverse) {
    x.hand.splice(hi, 1);
    x.available -= basis >= 0 ? Math.max(0, c.cost - x.field[basis].c.power) : c.cost;
    if (basis >= 0) { x.field.splice(basis, 1); x.raises--; }
  }
  if (has(c, 'DestroyOneEnemyBattle')) {
    if (target >= 0) y.field.splice(target, 1);
  } else if (has(c, 'TapAllEnemyBattle')) {
    y.field.forEach(u => { if (u.c.power !== 2) u.tap = true; });
  } else {
    const u = unit(c, !(reverse || basis >= 0 || has(c, 'NoSummonSickness')));
    if (has(c, 'JokerClearBattleArea')) {
      if (reverse || jokerClear(x, y, u)) { x.field = [u]; y.field = []; }
      else x.extra = true;
    } else x.field.push(u);
    if (has(c, 'RecoverWall')) { if (!preview) addWall(x); else if (x.walls.length < 9 && x.recoveries > 0) x.walls = [...x.walls, c]; }
    if (has(c, 'ChargeTopDeck')) { x.available++; x.mana++; if (!preview) x.deck.shift(); }
    if (has(c, 'Draw1') && !preview) draw(x);
    if (has(c, 'DiscardEnemyHand') && !preview && y.hand.length) y.hand.splice(0, 1);
  }
  return [x, y];
}
function charge(a, b) {
  if (!a.hand.length) return;
  const ranked = a.hand.map((c, i) => {
    let s = -value(c) * .12 + (c.cost > a.mana + 3 ? 90 : 0);
    if (canAttack(c) && c.cost <= a.mana + 1) s -= 110;
    if (spell(c) && !b.field.length) s += 300;
    return [i, s];
  }).sort((x, y) => y[1] - x[1]);
  if (a.mana >= 13 && a.hand.length <= 2) return;
  a.hand.splice(ranked[0][0], 1); a.mana++; a.available++;
}
function* summonOptions(a, b) {
    for (let i = 0; i < a.hand.length; i++) {
      const c = a.hand[i];
      const bases = [-1];
      if (a.raises > 0) a.field.forEach((u, j) => { if (canRaise(c, u)) bases.push(j); });
      for (const basis of bases) {
        if (basis < 0 && !spell(c) && a.field.length >= 6) continue;
        if (spell(c) && !b.field.length) continue;
        if (has(c, 'TapAllEnemyBattle') && !b.field.some(u => !u.tap && u.c.power !== 2)) continue;
        const cost = basis < 0 ? c.cost : Math.max(0, c.cost - a.field[basis].c.power);
        if (cost > a.available) continue;
        const targets = has(c, 'DestroyOneEnemyBattle') ? b.field.map((_, j) => j) : [-1];
        for (const target of targets) {
          const [x, y] = applySummon(a, b, i, basis, target, false, true);
          let bonus = (has(c, 'Draw1') ? 650 : 0) +
            (has(c, 'ChargeTopDeck') ? 900 : 0) + (has(c, 'DiscardEnemyHand') && b.hand.length ? 500 : 0);
          bonus -= value(c) * .3;
          if (basis >= 0 && a.field[basis].sick && a.field[basis].c.power === 7) bonus -= 3000;
          yield { x, y, bonus, move: [i, basis, target] };
        }
      }
    }
}
function expertSummon(a, b) {
  let beam = [{ a, b, bonus: 0, first: null }], best = null, bestScore = score(a, b) + 5;
  const seen = new Set();
  for (let depth = 0; depth < 6 && beam.length; depth++) {
    const next = [];
    for (const parent of beam) for (const opt of summonOptions(parent.a, parent.b)) {
      const bonus = parent.bonus + opt.bonus;
      const key = JSON.stringify([opt.x.hand.map(c => c.assetName).sort(), opt.x.available, opt.x.raises,
        opt.x.field.map(u => [u.c.assetName, u.tap, u.sick]).sort(),
        opt.y.field.map(u => [u.c.assetName, u.tap, u.sick]).sort(), opt.x.walls.length, opt.x.extra, bonus]);
      if (seen.has(key)) continue;
      seen.add(key);
      const first = parent.first ?? opt.move;
      const s = score(opt.x, opt.y) + bonus;
      if (s > bestScore) { bestScore = s; best = first; }
      next.push({ a: opt.x, b: opt.y, bonus, first, score: s });
    }
    next.sort((x, y) => y.score - x.score);
    beam = next.slice(0, 16);
  }
  return best;
}
function main(a, b) {
  for (let step = 0; step < 10; step++) {
    let best = null;
    if (a.mode === 'Expert') best = expertSummon(a, b);
    else {
      let bestScore = score(a, b) + 5;
      for (const opt of summonOptions(a, b)) {
        const s = score(opt.x, opt.y) + opt.bonus;
        if (s > bestScore) { bestScore = s; best = opt.move; }
      }
    }
    if (!best) break;
    const [x, y] = applySummon(a, b, ...best);
    Object.assign(a, x); Object.assign(b, y);
    a.stats.summons++;
  }
}
function battle(a, b, ai, bi) {
  const x = a.field[ai], y = b.field[bi], result = outcome(x.c, y.c);
  if (result <= 0) a.field.splice(ai, 1);
  if (result >= 0) b.field.splice(bi, 1);
}
function reverseWall(a, b) {
  const c = a.walls.shift();
  if (has(c, 'ShieldTrigger') && (spell(c) || a.field.length < 6)) {
    a.stats.reverses++;
    let target = -1;
    if (has(c, 'DestroyOneEnemyBattle') && b.field.length)
      target = b.field.reduce((best, u, i) => best < 0 || value(u.c) > value(b.field[best].c) ? i : best, -1);
    const [x, y] = applySummon(a, b, c, -1, target, true);
    Object.assign(a, x); Object.assign(b, y);
  } else if (a.hand.length < 10) a.hand.push(c);
}
function* attackOptions(a, b) {
  for (let i = 0; i < a.field.length; i++) {
    if (!ready(a.field[i])) continue;
    yield [i, -1];
    if (b.walls.length) for (let j = 0; j < b.field.length; j++)
      if (b.field[j].tap) yield [i, j];
  }
}
function forecastValue(a, b) {
  const w = profiles[a.mode];
  const untap = p => ({ ...p, field: p.field.map(u => ({ ...u, tap: false, sick: false })) });
  const reply = pressure(untap(b), a);
  const future = pressure(untap(a), b);
  if (a.extra && future >= 900000) return 11000000;
  let v = (9 - b.walls.length) * 1600 * w.attack + a.walls.length * 900 * w.defense;
  v -= reply >= 900000 ? (a.extra ? 18000 : 2000000) : reply * 1.1 * w.defense;
  v += Math.min(future, 12000) * (a.extra ? .7 : .12) * w.attack;
  if (a.extra) v += 2500;
  v += a.field.reduce((n, u) => n + value(u.c) * .7 * w.material + (canAttack(u.c) ? 500 * w.attack : 0), 0);
  v -= b.field.reduce((n, u) => n + value(u.c) * .75 * w.material, 0);
  return v;
}
function forecastMove(a, b, move, depth, budget) {
  const [i, target] = move, guards = b.field.map((u, j) => j).filter(j => guard(b.field[j]));
  const x = clone(a), y = clone(b), attacker = x.field[i];
  attacker.tap = true;
  let worst;
  if (target < 0 && !y.walls.length) worst = 20000000;
  else {
    if (target >= 0) battle(x, y, i, target);
    else y.walls = y.walls.slice(Math.min(breaks(attacker), y.walls.length));
    worst = forecastCombat(x, y, depth - 1, budget).score;
  }
  for (const g of guards) {
    const bx = clone(a), by = clone(b);
    bx.field[i].tap = true; by.field[g].tap = true;
    battle(bx, by, i, g);
    worst = Math.min(worst, forecastCombat(bx, by, depth - 1, budget).score);
  }
  return worst;
}
function forecastCombat(a, b, depth, budget) {
  let best = { score: forecastValue(a, b), move: null };
  if (depth <= 0 || budget.nodes >= 256) return best;
  if (pressure(a, b) >= 900000) best = { score: -Infinity, move: null };
  budget.nodes++;
  for (const move of attackOptions(a, b)) {
    if (budget.nodes >= 256) break;
    const s = forecastMove(a, b, move, depth, budget);
    if (s > best.score + 5) best = { score: s, move };
  }
  return best;
}
function combat(a, b) {
  let moves = 0;
  while (moves++ < 12) {
    const options = a.field.map((u, i) => [u, i]).filter(([u]) => ready(u));
    if (!options.length) break;
    const w = profiles[a.mode];
    let best = null, top = -Infinity;
    if (a.mode === 'Expert') {
      best = forecastCombat(a, b, 6, { nodes: 0 }).move;
      if (!best) break;
      top = Infinity;
    } else for (const [u, i] of options) {
      const preference = a.mode === 'Aggressive' ? 1100 : a.mode === 'Cautious' ? -550 : 0;
      let wall = b.walls.length === 0 ? 1000000 : Math.min(breaks(u), b.walls.length) * 1100 * w.attack + preference;
      const blocks = b.field.filter(guard);
      if (blocks.length) wall = Math.min(wall, ...blocks.map(g =>
        (outcome(u.c, g.c) >= 0 ? value(g.c) * .55 : 0) -
        (outcome(u.c, g.c) <= 0 ? value(u.c) * .55 : 0)));
      if (wall > top) { top = wall; best = [i, -1]; }
      if (b.walls.length > 0) b.field.forEach((v, j) => {
        if (!v.tap) return;
        const result = outcome(u.c, v.c);
        const s = (result >= 0 ? value(v.c) : 0) - (result <= 0 ? value(u.c) : 0);
        if (s > top) { top = s; best = [i, j]; }
      });
    }
    if (!best || top < -600 * w.defense) break;
    const [i, target] = best, u = a.field[i]; u.tap = true;
    if (target >= 0) a.stats.unitAttacks++;
    else a.stats.wallAttacks++;
    const guards = b.field.map((v, j) => [v, j]).filter(([v]) => guard(v));
    if (guards.length) {
      guards.sort(([x], [y]) => outcome(u.c, x.c) - outcome(u.c, y.c) || value(x.c) - value(y.c));
      const [g, j] = guards[0];
      const protect = b.mode === 'Cautious' && (b.walls.length <= 3 || breaks(u) === 2) &&
        value(g.c) < (b.walls.length <= 2 ? 5000 : 2600);
      const protectUnit = target >= 0 && outcome(u.c, b.field[target].c) >= 0 &&
        (outcome(u.c, g.c) <= 0 || value(b.field[target].c) > value(g.c));
      if (target >= 0 ? protectUnit : !b.walls.length || outcome(u.c, g.c) < 0 || protect ||
          (b.walls.length <= breaks(u) && outcome(u.c, g.c) === 0)) {
        b.stats.blocks++; g.tap = true; battle(a, b, i, j); continue;
      }
    }
    if (target >= 0) { battle(a, b, i, target); continue; }
    if (!b.walls.length) return true;
    const n = Math.min(breaks(u), b.walls.length);
    for (let k = 0; k < n; k++) reverseWall(b, a);
  }
  return false;
}
function game(seed, firstMode, secondMode) {
  const random = rng(seed);
  const ps = [player(shuffled(random), firstMode), player(shuffled(random), secondMode)];
  const finish = winner => {
    for (const p of ps) {
      totals[p.mode].games++;
      for (const k of Object.keys(p.stats)) totals[p.mode][k] += p.stats[k];
    }
    return winner;
  };
  let turn = 0, first = true, extra = false;
  for (let round = 0; round < 240; round++) {
    const a = ps[turn], b = ps[1 - turn];
    a.stats.turns++;
    if (!first) draw(a);
    a.available = a.mana; a.field.forEach(u => { u.tap = false; u.sick = false; });
    charge(a, b); main(a, b);
    if (combat(a, b)) return finish(turn);
    extra = a.extra; a.extra = false;
    if (!extra) turn = 1 - turn;
    first = false;
    if (!a.deck.length && !b.deck.length) return finish(-1);
  }
  return finish(-1);
}
const totals = Object.fromEntries(modes.map(mode => [mode, { games: 0, turns: 0, summons: 0,
  wallAttacks: 0, unitAttacks: 0, blocks: 0, reverses: 0 }]));
const results = [];
for (let i = 0; i < modes.length; i++) for (let j = i + 1; j < modes.length; j++) {
  const row = { matchup: [modes[i], modes[j]], wins: [0, 0], draws: 0, firstWins: [0, 0] };
  for (let n = 0; n < pairsPerMatchup; n++) {
    const seed = 100000 + i * 10000 + j * 1000 + n;
    for (let swap = 0; swap < 2; swap++) {
      const winner = game(seed, swap ? modes[j] : modes[i], swap ? modes[i] : modes[j]);
      if (winner < 0) row.draws++;
      else { const who = swap ? 1 - winner : winner; row.wins[who]++; if (winner === 0) row.firstWins[who]++; }
    }
  }
  results.push(row);
  console.log(JSON.stringify(row));
}
fs.writeFileSync(resultPath, JSON.stringify({
  model: 'Approximate headless advanced-rules simulation; Expert uses a beam and bounded combat forecast, not the Unity CPU search',
  gamesPerPair: pairsPerMatchup * 2, results, totals
}, null, 2) + '\n');
