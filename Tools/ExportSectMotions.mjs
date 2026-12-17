import {castCel,castCount} from './PixelCasts.mjs';
import {readFileSync, writeFileSync} from 'node:fs';

// Map uses the same 3 authored stops as the arena, on the currently equipped character.
const root = new URL('../Assets/SkillTrial/Resources/SkillTrial/', import.meta.url);
const read = name => JSON.parse(readFileSync(new URL(name,root),'utf8').replace(/^\uFEFF/, ''));
const skills = read('catalog.json').skills;
const fx = read('PixelFX/clips.json').clips;
const moves = skills.map(({id})=>{
    const row = id==='PT01-1' ? 101 : id==='VK01-1' ? 100 : (Number(id.slice(2,4))-1)*2+Number(id[5])-1;
    if(!fx.some(c=>c.skill===id) || !Number.isInteger(row)) throw Error(id);
    return {id, stops:[0,4,8,11,15].flatMap(f=>castCel(row,f).v)};
});
if(moves.length!==castCount || new Set(moves.map(m=>m.stops.join())).size!==castCount)
    throw Error("Missing or repeated move");
writeFileSync(new URL('SectMotions.json',root), '{"moves":[\n'+moves.map(m=>JSON.stringify(m)).join(',\n')+'\n]}\n');
console.log(moves.length+' different movement sequences verified');
