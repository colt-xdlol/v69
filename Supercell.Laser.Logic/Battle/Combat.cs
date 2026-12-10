namespace Supercell.Laser.Logic.Battle;
public static partial class BattleSimulation
{
    public static void damage(Duel d, int owner, int amount, bool super)
    {
        var target = d.heroes[1 - owner];
        if (target.hp <= 0 || amount <= 0 || d.resetAt >= 0 || d.winner >= 0)
            return;
        int dealt = Math.Min(target.hp, amount);
        target.hp -= dealt;
        var chars = Csv.table(Csv.Class.character);
        int mul = 0;
        if (chars != null)
        {
            var value = chars.value(d.heroes[owner].character, super ? "UltiChargeUltiMul" : "UltiChargeMul");
            if (!value.empty())
                mul = int.Parse(value);
        }

        var h = d.heroes[owner];
        h.superCharge = Math.Min(4000, h.superCharge + dealt * mul / 100);
        if (target.hp == 0)
        {
            target.moving = false;
            target.walking = false;
            d.killedBy = owner;
            d.killedPlayer = 1 - owner;
            d.killTick = d.tick;
            d.roundWinners.push_back(owner);
            d.resetAt = d.tick + d.Rules.RoundPauseTicks;
            if (d.currentHero[1 - owner] + 1 >= (int)(d.teams[1 - owner].size()))
            {
                d.winner = owner;
                d.resetAt = -1;
                int brawler = d.teams[0][d.currentHero[0]];
                var skin = d.skins.find(brawler);
                d.result = new(owner == 0, brawler, skin == d.skins.end() ? -1 : skin.second, d.variation);
            }
        }
    }

    public static void fire(Duel d, int owner, Input input, bool super)
    {
        var h = d.heroes[owner];
        var sk = Csv.skill(super ? h.ultimate : h.weapon);
        if (sk == null || d.resetAt >= 0 || d.winner >= 0 || h.hp <= 0 || h.cooldown > 0 || (super ? h.superCharge < 4000 : h.ammo < 1000))
            return;
        int angle = BattleMath.angle(input.x, input.y); // Aim vector, V55 fireSkill.
        if (input.automatic)
            angle = BattleMath.angle(d.heroes[1 - owner].x - h.x, d.heroes[1 - owner].y - h.y);
        if (sk.behavior == "Charge")
        {
            if (sk.chargeSpeed <= 0)
                return;
            h.chargeSpeed = sk.chargeSpeed;
            h.chargeTicks = Math.Max(1, sk.range * 1000 / (h.chargeSpeed * d.Rules.TickMs));
            h.chargeDamage = battleStat(sk.damage, d.Rules);
            h.chargeHit = false;
            h.angle = angle;
        }
        else
        {
            if (sk.behavior != "Attack" || sk.projectiles.empty())
                return;
            foreach (var id in sk.projectiles)
            {
                var p = Csv.projectile(id);
                if (p == null || !p.supported || p.speed <= 0)
                    return;
            }

            int count = Math.Max(1, sk.bullets);
            // Immediate execution consumes the activation tick. Subsequent volleys
            // run while TicksActive remains positive (V55 Skill.Activate/Tick).
            int active = Math.Max(0, sk.activeMs - (sk.immediate ? d.Rules.TickMs : 0));
            int volleys = sk.betweenMs > 0 ? Math.Max(1, (active + sk.betweenMs - 1) / sk.betweenMs) : 1;
            if (d.shots.size() + count * volleys > (int)(d.Rules.MaxProjectiles))
                return;
            for (int volley = 0; volley < volleys; ++volley)
                for (int i = 0; i < count; ++i)
                {
                    int spread = count > 1 ? -sk.spread / 2 + sk.spread * i / (count - 1) : 0;
                    int shotAngle = BattleMath.normalize(angle + spread);
                    int projectile = sk.projectiles[(h.attackSequence + volley + i) % sk.projectiles.size()];
                    if (h.skin >= 0 && h.skin < (int)(Csv.skins().size()))
                    {
                        foreach (var replacement in Csv.skins()[h.skin].projectiles)
                        {
                            if (Csv.projectile(replacement).logicName == Csv.projectile(projectile).logicName)
                            {
                                projectile = replacement;
                                break;
                            }
                        }
                    }

                    d.shots.push_back(new Shot(d.nextObject++, projectile, owner, h.x, h.y, h.x, h.y, shotAngle, sk.range, battleStat(sk.damage, d.Rules), 0, 0, false, super, 0, 0, 1, 0, 0, 0, 0));
                    var shot = d.shots.back();
                    shot.due = d.tick + ticks(sk.castMs + (volley + (sk.immediate ? 0 : 1)) * sk.betweenMs, d.Rules);
                    shot.range = Math.Max(1, sk.range);
                    var character = Csv.characters()[h.character];
                    shot.z = character.projectileZ > 0 ? character.projectileZ : d.Rules.ProjectileHeight;
                    if (sk.twoGuns)
                    {
                        int side = character.twoWeaponOffset * d.Rules.TwoWeaponSidePercent / 100 * ((h.attackSequence + volley) % 2 == 0 ? 1 : -1);
                        int forward = d.Rules.TwoWeaponForward;
                        shot.offsetX = (BattleMath.cos(angle) * forward - BattleMath.sin(angle) * side) / 1024;
                        shot.offsetY = (BattleMath.sin(angle) * forward + BattleMath.cos(angle) * side) / 1024;
                    }
                }

            h.attackSequence += volleys;
        }

        if (super)
            h.superCharge = 0;
        else
            h.ammo -= 1000;
        h.cooldown = ticks(sk.cooldownMs + sk.castMs + sk.activeMs, d.Rules);
        h.attackTick = 0;
        h.attackAngle = angle;
    }

    public static void advanceRound(Duel d)
    {
        if (d.resetAt < 0 || d.tick < d.resetAt || d.winner >= 0)
            return;
        ++d.currentHero[d.killedPlayer];
        ++d.round;
        d.roundStart = d.tick;
        d.resetAt = -1;
        d.shots.clear();
        for (int i = 0; i < 2; ++i)
        {
            int charge = d.heroes[i].superCharge;
            int character = d.teams[i][d.currentHero[i]];
            var skin = d.skins.find(character);
            d.heroes[i] = makeHero(character, i == 0 && skin != d.skins.end() ? skin.second : -1, d.spawnX[i], d.spawnY[i], d.Rules);
            d.heroes[i].superCharge = charge;
            d.heroes[i].angle = d.heroes[i].attackAngle = i == 0 ? 270 : 90;
        }
    }

    // V55 swept projectile collision: substeps cannot tunnel through a tile or a hero.
    public static void combat(Duel d)
    {
        foreach (var h in d.heroes)
        {
            h.attackTick = Math.Min(63, h.attackTick + 1);
            if (h.cooldown > 0)
                --h.cooldown;
            if (Csv.skill(h.weapon) is { } sk)
            {
                // Ammo refills gradually, 1000 per RechargeTime, so the client bar fills smoothly.
                if (sk.rechargeMs > 0)
                    h.ammo = Math.Min(sk.maxCharge * 1000, h.ammo + 1000 * d.Rules.TickMs / sk.rechargeMs);
            }
        }

        foreach (var p in d.shots)
        {
            if (p.due > d.tick)
                continue;
            if (d.resetAt >= 0 || d.winner >= 0)
            {
                if (p.state == 0)
                    p.state = 1;
            }

            if (p.age++ == 0)
            {
                var owner = d.heroes[p.owner];
                p.x = p.startX = owner.x + p.offsetX;
                p.y = p.startY = owner.y + p.offsetY;
                continue; // Send the launch before advancing the first step.
            }

            if (p.state != 0)
            {
                ++p.ended;
                continue;
            }

            var data = Csv.projectile(p.data);
            int distance = Math.Min(p.remaining, data.speed * d.Rules.TickMs / 1000);
            int steps = Math.Max(1, (distance + d.Rules.CollisionStep - 1) / d.Rules.CollisionStep);
            int x = p.x, y = p.y;
            for (int i = 1; i <= steps; ++i)
            {
                p.x = x + BattleMath.cos(p.angle) * distance * i / (1024 * steps);
                p.y = y + BattleMath.sin(p.angle) * distance * i / (1024 * steps);
                if (p.x < 0 || p.y < 0 || p.x >= d.width * tile || p.y >= d.height * tile || (!data.passesWalls && solidPoint(d, p.x, p.y)))
                {
                    p.x = clampi(p.x, 0, d.width * tile - 1);
                    p.y = clampi(p.y, 0, d.height * tile - 1);
                    p.state = 2;
                    break;
                }

                var target = d.heroes[1 - p.owner];
                long dx = target.x - p.x, dy = target.y - p.y;
                int targetRadius = Csv.characters()[target.character].collisionRadius;
                int radius = (targetRadius > 0 ? targetRadius : d.Rules.HitRadius) + data.radius;
                if (!p.hit && target.hp > 0 && dx * dx + dy * dy <= (long)(radius) * radius)
                {
                    damage(d, p.owner, p.damage, p.super);
                    p.hit = true;
                    if (!data.piercing)
                    {
                        p.state = 3;
                        break;
                    }
                }
            }

            p.remaining -= distance;
            p.progress = clampi((p.range - p.remaining) * 1000 / p.range, 0, 1000);
            if (p.remaining <= 0 && p.state == 0)
                p.state = 1;
        }

        d.shots.RemoveAll(p => p.state != 0 && p.ended >= d.Rules.ProjectileEndTicks);
    }

    public static void charge(Duel d, Hero hero)
    {
        --hero.chargeTicks;
        int distance = hero.chargeSpeed * d.Rules.TickMs / 1000;
        for (int moved = 0; moved < distance; moved += d.Rules.CollisionStep)
        {
            int amount = Math.Min(d.Rules.CollisionStep, distance - moved);
            if (!slide(d, hero, hero.x + BattleMath.cos(hero.angle) * amount / 1024, hero.y + BattleMath.sin(hero.angle) * amount / 1024))
            {
                hero.chargeTicks = 0;
                break;
            }

            var enemy = d.heroes[1];
            if (!hero.chargeHit && Math.Sqrt(Math.Pow(enemy.x - hero.x, 2) + Math.Pow(enemy.y - hero.y, 2)) <= d.Rules.HitRadius * 2)
            {
                damage(d, 0, hero.chargeDamage, true);
                hero.chargeHit = true;
            }
        }

        hero.walking = true;
    }
}
