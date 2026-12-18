using System;
using System.IO;
using System.Numerics;
using Raylib_cs;

namespace SpaceShooterRaylib;

struct Bullet
{
    public Vector2 Pos;
    public Vector2 Vel;
    public float Radius;
    public float Rotation;
    public bool Active;
    public bool FromEnemy;
}

struct Asteroid
{
    public Vector2 Pos;
    public Vector2 Vel;
    public float Radius;
    public float Rotation;
    public float RotSpeed;
    public int Hp;
    public float HitFlash;
    public bool Active;
}

struct Enemy
{
    public Vector2 Pos;
    public Vector2 Vel;
    public float Radius;
    public int Hp;
    public float ShootTimer;
    public float HitFlash;
    public bool Active;
}

struct Particle
{
    public Vector2 Pos;
    public Vector2 Vel;
    public float Life;
    public float MaxLife;
    public float Size;
    public Color Color;
    public bool Active;
}

struct Star
{
    public Vector2 Pos;
    public float Speed;
    public float Size;
}

static class Program
{
    const int ScreenW = 800;
    const int ScreenH = 600;
    const int MaxBullets = 64;
    const int MaxAsteroids = 24;
    const int MaxEnemies = 8;
    const int MaxParticles = 160;
    const int MaxStars = 90;

    static Sound LoadSoundOrEmpty(string wavPath)
    {
        if (File.Exists(wavPath))
        {
            return Raylib.LoadSound(wavPath);
        }

        return new Sound();
    }

    static Texture2D CreateFallbackShipTexture()
    {
        Image img = Raylib.GenImageColor(64, 64, Color.Blank);
        Raylib.ImageDrawTriangle(ref img, new Vector2(32, 6), new Vector2(10, 56), new Vector2(54, 56), Color.SkyBlue);
        Raylib.ImageDrawRectangle(ref img, 27, 32, 10, 20, Color.RayWhite);
        Texture2D tex = Raylib.LoadTextureFromImage(img);
        Raylib.UnloadImage(img);
        return tex;
    }

    static Texture2D CreateFallbackAsteroidTexture()
    {
        Image img = Raylib.GenImageColor(48, 48, Color.Blank);
        Raylib.ImageDrawCircle(ref img, 24, 24, 20, Color.Brown);
        Raylib.ImageDrawCircle(ref img, 17, 19, 5, Color.DarkBrown);
        Raylib.ImageDrawCircle(ref img, 31, 29, 5, Color.DarkBrown);
        Texture2D tex = Raylib.LoadTextureFromImage(img);
        Raylib.UnloadImage(img);
        return tex;
    }

    static Texture2D CreateFallbackEnemyTexture()
    {
        Image img = Raylib.GenImageColor(64, 64, Color.Blank);
        Raylib.ImageDrawTriangle(ref img, new Vector2(10, 10), new Vector2(54, 10), new Vector2(32, 56), Color.Maroon);
        Raylib.ImageDrawCircle(ref img, 32, 26, 8, Color.Orange);
        Texture2D tex = Raylib.LoadTextureFromImage(img);
        Raylib.UnloadImage(img);
        return tex;
    }

    static Texture2D CreateFallbackLaserTexture(Color color)
    {
        Image img = Raylib.GenImageColor(12, 32, Color.Blank);
        Raylib.ImageDrawRectangle(ref img, 3, 2, 6, 28, color);
        Texture2D tex = Raylib.LoadTextureFromImage(img);
        Raylib.UnloadImage(img);
        return tex;
    }

    static Texture2D LoadTextureOrFallback(string path, Func<Texture2D> fallback)
    {
        return File.Exists(path) ? Raylib.LoadTexture(path) : fallback();
    }

    static void SpawnParticles(Particle[] particles, Vector2 pos, Color color, int count, float speedMax)
    {
        int spawned = 0;
        for (int i = 0; i < MaxParticles && spawned < count; i++)
        {
            if (!particles[i].Active)
            {
                float angle = Raylib.GetRandomValue(0, 360) * Raylib.DEG2RAD;
                float speed = Raylib.GetRandomValue(20, (int)(speedMax * 100.0f)) / 100.0f;
                particles[i].Pos = pos;
                particles[i].Vel = new Vector2(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed);
                particles[i].MaxLife = Raylib.GetRandomValue(20, 55) / 100.0f;
                particles[i].Life = particles[i].MaxLife;
                particles[i].Size = Raylib.GetRandomValue(2, 5);
                particles[i].Color = color;
                particles[i].Active = true;
                spawned++;
            }
        }
    }

    static void SpawnBullet(Bullet[] bullets, Vector2 pos, Vector2 vel, float radius, float rotation, bool fromEnemy)
    {
        for (int i = 0; i < MaxBullets; i++)
        {
            if (!bullets[i].Active)
            {
                bullets[i].Pos = pos;
                bullets[i].Vel = vel;
                bullets[i].Radius = radius;
                bullets[i].Rotation = rotation;
                bullets[i].FromEnemy = fromEnemy;
                bullets[i].Active = true;
                break;
            }
        }
    }

    static void Main()
    {
        Raylib.InitWindow(ScreenW, ScreenH, "Space Shooter - Raylib C#");
        Raylib.InitAudioDevice();
        Raylib.SetTargetFPS(60);

        Texture2D shipTex = LoadTextureOrFallback("assets/playerShip1_blue.png", CreateFallbackShipTexture);
        Texture2D playerLaserTex = LoadTextureOrFallback("assets/laserBlue02.png", () => CreateFallbackLaserTexture(Color.SkyBlue));
        Texture2D enemyTex = LoadTextureOrFallback("assets/enemyRed4.png", CreateFallbackEnemyTexture);
        Texture2D enemyLaserTex = LoadTextureOrFallback("assets/laserRed01.png", () => CreateFallbackLaserTexture(Color.Red));
        Texture2D asteroidTex = LoadTextureOrFallback("assets/meteorBrown_med1.png", CreateFallbackAsteroidTexture);

        Sound laserSfx = LoadSoundOrEmpty("assets/laser.wav");
        Sound hitSfx = LoadSoundOrEmpty("assets/hit.wav");
        Sound boomSfx = LoadSoundOrEmpty("assets/explosion.wav");

        Star[] stars = new Star[MaxStars];
        for (int i = 0; i < MaxStars; i++)
        {
            stars[i] = new Star
            {
                Pos = new Vector2(Raylib.GetRandomValue(0, ScreenW), Raylib.GetRandomValue(0, ScreenH)),
                Speed = Raylib.GetRandomValue(35, 190),
                Size = Raylib.GetRandomValue(1, 3)
            };
        }

        Bullet[] bullets = new Bullet[MaxBullets];
        Asteroid[] asteroids = new Asteroid[MaxAsteroids];
        Enemy[] enemies = new Enemy[MaxEnemies];
        Particle[] particles = new Particle[MaxParticles];

        Vector2 playerPos = new Vector2(ScreenW / 2.0f, ScreenH - 75.0f);
        const float playerSpeed = 430.0f;
        const float playerRadius = 22.0f;
        int playerHp = 3;
        float invulnTimer = 0.0f;
        float fireCooldown = 0.0f;

        float asteroidSpawnTimer = 0.6f;
        float enemySpawnTimer = 4.0f;
        float screenShake = 0.0f;

        int score = 0;
        float distanceKm = 0.0f;
        bool gameOver = false;

        while (!Raylib.WindowShouldClose())
        {
            float dt = Raylib.GetFrameTime();
            if (dt > 0.05f) dt = 0.05f;

            if (gameOver && Raylib.IsKeyPressed(KeyboardKey.R))
            {
                playerPos = new Vector2(ScreenW / 2.0f, ScreenH - 75.0f);
                playerHp = 3;
                invulnTimer = 0.0f;
                fireCooldown = 0.0f;
                asteroidSpawnTimer = 0.5f;
                enemySpawnTimer = 3.5f;
                screenShake = 0.0f;
                score = 0;
                distanceKm = 0.0f;
                gameOver = false;

                Array.Clear(bullets);
                Array.Clear(asteroids);
                Array.Clear(enemies);
                Array.Clear(particles);
            }

            for (int i = 0; i < MaxStars; i++)
            {
                stars[i].Pos.Y += stars[i].Speed * dt * (gameOver ? 0.25f : 1.0f);
                if (stars[i].Pos.Y > ScreenH)
                {
                    stars[i].Pos.Y = 0.0f;
                    stars[i].Pos.X = Raylib.GetRandomValue(0, ScreenW);
                }
            }

            if (!gameOver)
            {
                distanceKm += dt * 1.4f;

                if (invulnTimer > 0.0f) invulnTimer -= dt;
                if (fireCooldown > 0.0f) fireCooldown -= dt;
                if (screenShake > 0.0f) screenShake = MathF.Max(0.0f, screenShake - dt * 28.0f);

                float moveDir = 0.0f;
                if (Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A)) moveDir -= 1.0f;
                if (Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D)) moveDir += 1.0f;

                playerPos.X = Math.Clamp(playerPos.X + moveDir * playerSpeed * dt, 45.0f, ScreenW - 45.0f);

                if ((Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsMouseButtonDown(MouseButton.Left)) && fireCooldown <= 0.0f)
                {
                    SpawnBullet(bullets, new Vector2(playerPos.X, playerPos.Y - 32.0f),
                        new Vector2(0.0f, -660.0f), 6.0f, 0.0f, false);
                    SpawnParticles(particles, new Vector2(playerPos.X, playerPos.Y - 32.0f), Color.SkyBlue, 5, 110.0f);
                    Raylib.PlaySound(laserSfx);
                    fireCooldown = 0.16f;
                }

                asteroidSpawnTimer -= dt;
                if (asteroidSpawnTimer <= 0.0f)
                {
                    for (int i = 0; i < MaxAsteroids; i++)
                    {
                        if (!asteroids[i].Active)
                        {
                            float scale = Raylib.GetRandomValue(85, 130) / 100.0f;
                            float baseRadius = asteroidTex.Width > 0 ? asteroidTex.Width * 0.42f : 22.0f;
                            float radius = baseRadius * scale;
                            asteroids[i] = new Asteroid
                            {
                                Pos = new Vector2(Raylib.GetRandomValue(45, ScreenW - 45), -radius - 15.0f),
                                Vel = new Vector2(Raylib.GetRandomValue(-55, 55), Raylib.GetRandomValue(140, 270) + distanceKm * 1.8f),
                                Radius = radius,
                                Rotation = Raylib.GetRandomValue(0, 360),
                                RotSpeed = Raylib.GetRandomValue(-120, 120),
                                Hp = scale > 1.08f ? 2 : 1,
                                HitFlash = 0.0f,
                                Active = true
                            };
                            break;
                        }
                    }
                    asteroidSpawnTimer = MathF.Max(0.25f, 0.85f - distanceKm * 0.006f);
                }

                enemySpawnTimer -= dt;
                if (enemySpawnTimer <= 0.0f)
                {
                    for (int i = 0; i < MaxEnemies; i++)
                    {
                        if (!enemies[i].Active)
                        {
                            float dirX = Raylib.GetRandomValue(0, 1) == 0 ? -95.0f : 95.0f;
                            enemies[i] = new Enemy
                            {
                                Pos = new Vector2(Raylib.GetRandomValue(70, ScreenW - 70), -35.0f),
                                Vel = new Vector2(dirX, 95.0f),
                                Radius = 24.0f,
                                Hp = 2,
                                ShootTimer = 1.1f,
                                HitFlash = 0.0f,
                                Active = true
                            };
                            break;
                        }
                    }
                    enemySpawnTimer = Raylib.GetRandomValue(35, 60) / 10.0f;
                }

                for (int i = 0; i < MaxBullets; i++)
                {
                    if (!bullets[i].Active) continue;
                    bullets[i].Pos += bullets[i].Vel * dt;
                    if (bullets[i].Pos.Y < -40.0f || bullets[i].Pos.Y > ScreenH + 40.0f ||
                        bullets[i].Pos.X < -40.0f || bullets[i].Pos.X > ScreenW + 40.0f)
                    {
                        bullets[i].Active = false;
                    }
                }

                for (int i = 0; i < MaxAsteroids; i++)
                {
                    if (!asteroids[i].Active) continue;
                    asteroids[i].Pos += asteroids[i].Vel * dt;
                    asteroids[i].Rotation += asteroids[i].RotSpeed * dt;
                    if (asteroids[i].HitFlash > 0.0f) asteroids[i].HitFlash -= dt;

                    if (asteroids[i].Pos.X < asteroids[i].Radius)
                    {
                        asteroids[i].Pos.X = asteroids[i].Radius;
                        asteroids[i].Vel.X = MathF.Abs(asteroids[i].Vel.X);
                    }
                    else if (asteroids[i].Pos.X > ScreenW - asteroids[i].Radius)
                    {
                        asteroids[i].Pos.X = ScreenW - asteroids[i].Radius;
                        asteroids[i].Vel.X = -MathF.Abs(asteroids[i].Vel.X);
                    }

                    if (asteroids[i].Pos.Y > ScreenH + 60.0f)
                    {
                        asteroids[i].Active = false;
                        continue;
                    }

                    for (int b = 0; b < MaxBullets; b++)
                    {
                        if (!bullets[b].Active || bullets[b].FromEnemy) continue;
                        if (Raylib.CheckCollisionCircles(bullets[b].Pos, bullets[b].Radius, asteroids[i].Pos, asteroids[i].Radius))
                        {
                            bullets[b].Active = false;
                            asteroids[i].Hp -= 1;
                            asteroids[i].HitFlash = 0.08f;
                            SpawnParticles(particles, bullets[b].Pos, Color.RayWhite, 6, 150.0f);

                            if (asteroids[i].Hp <= 0)
                            {
                                asteroids[i].Active = false;
                                score += 100;
                                screenShake = 5.0f;
                                SpawnParticles(particles, asteroids[i].Pos, Color.Orange, 18, 240.0f);
                                Raylib.PlaySound(boomSfx);
                            }
                            else
                            {
                                Raylib.PlaySound(hitSfx);
                            }
                            break;
                        }
                    }

                    if (asteroids[i].Active && invulnTimer <= 0.0f)
                    {
                        if (Raylib.CheckCollisionCircles(playerPos, playerRadius, asteroids[i].Pos, asteroids[i].Radius * 0.85f))
                        {
                            asteroids[i].Active = false;
                            playerHp -= 1;
                            invulnTimer = 1.2f;
                            screenShake = 11.0f;
                            SpawnParticles(particles, playerPos, Color.Red, 24, 280.0f);
                            Raylib.PlaySound(boomSfx);
                            if (playerHp <= 0) gameOver = true;
                        }
                    }
                }

                for (int i = 0; i < MaxEnemies; i++)
                {
                    if (!enemies[i].Active) continue;
                    enemies[i].Pos += enemies[i].Vel * dt;
                    if (enemies[i].HitFlash > 0.0f) enemies[i].HitFlash -= dt;

                    if (enemies[i].Pos.X < 45.0f)
                    {
                        enemies[i].Pos.X = 45.0f;
                        enemies[i].Vel.X = MathF.Abs(enemies[i].Vel.X);
                    }
                    else if (enemies[i].Pos.X > ScreenW - 45.0f)
                    {
                        enemies[i].Pos.X = ScreenW - 45.0f;
                        enemies[i].Vel.X = -MathF.Abs(enemies[i].Vel.X);
                    }

                    enemies[i].ShootTimer -= dt;
                    if (enemies[i].ShootTimer <= 0.0f && enemies[i].Pos.Y > 25.0f && enemies[i].Pos.Y < ScreenH * 0.65f)
                    {
                        Vector2 dir = playerPos - enemies[i].Pos;
                        float len = dir.Length();
                        if (len > 0.001f)
                        {
                            dir /= len;
                            float angleDeg = MathF.Atan2(dir.Y, dir.X) * Raylib.RAD2DEG + 90.0f;
                            SpawnBullet(bullets, new Vector2(enemies[i].Pos.X, enemies[i].Pos.Y + 24.0f),
                                dir * 320.0f, 6.5f, angleDeg, true);
                        }
                        enemies[i].ShootTimer = 1.5f;
                    }

                    if (enemies[i].Pos.Y > ScreenH + 50.0f)
                    {
                        enemies[i].Active = false;
                        continue;
                    }

                    for (int b = 0; b < MaxBullets; b++)
                    {
                        if (!bullets[b].Active || bullets[b].FromEnemy) continue;
                        if (Raylib.CheckCollisionCircles(bullets[b].Pos, bullets[b].Radius, enemies[i].Pos, enemies[i].Radius))
                        {
                            bullets[b].Active = false;
                            enemies[i].Hp -= 1;
                            enemies[i].HitFlash = 0.08f;
                            SpawnParticles(particles, bullets[b].Pos, Color.Orange, 7, 160.0f);

                            if (enemies[i].Hp <= 0)
                            {
                                enemies[i].Active = false;
                                score += 250;
                                screenShake = 7.0f;
                                SpawnParticles(particles, enemies[i].Pos, Color.Red, 22, 260.0f);
                                Raylib.PlaySound(boomSfx);
                            }
                            else
                            {
                                Raylib.PlaySound(hitSfx);
                            }
                            break;
                        }
                    }

                    if (enemies[i].Active && invulnTimer <= 0.0f)
                    {
                        if (Raylib.CheckCollisionCircles(playerPos, playerRadius, enemies[i].Pos, enemies[i].Radius))
                        {
                            enemies[i].Active = false;
                            playerHp -= 1;
                            invulnTimer = 1.2f;
                            screenShake = 11.0f;
                            SpawnParticles(particles, playerPos, Color.Red, 24, 280.0f);
                            Raylib.PlaySound(boomSfx);
                            if (playerHp <= 0) gameOver = true;
                        }
                    }
                }

                if (invulnTimer <= 0.0f)
                {
                    for (int b = 0; b < MaxBullets; b++)
                    {
                        if (!bullets[b].Active || !bullets[b].FromEnemy) continue;
                        if (Raylib.CheckCollisionCircles(bullets[b].Pos, bullets[b].Radius, playerPos, playerRadius * 0.8f))
                        {
                            bullets[b].Active = false;
                            playerHp -= 1;
                            invulnTimer = 1.2f;
                            screenShake = 10.0f;
                            SpawnParticles(particles, playerPos, Color.Red, 18, 230.0f);
                            Raylib.PlaySound(hitSfx);
                            if (playerHp <= 0) gameOver = true;
                            break;
                        }
                    }
                }
            }

            for (int i = 0; i < MaxParticles; i++)
            {
                if (!particles[i].Active) continue;
                particles[i].Pos += particles[i].Vel * dt;
                particles[i].Life -= dt;
                if (particles[i].Life <= 0.0f) particles[i].Active = false;
            }

            Raylib.BeginDrawing();
            Raylib.ClearBackground(new Color(10, 12, 24, 255));

            Vector2 shakeOffset = Vector2.Zero;
            if (screenShake > 0.0f)
            {
                shakeOffset.X = Raylib.GetRandomValue(-(int)screenShake, (int)screenShake);
                shakeOffset.Y = Raylib.GetRandomValue(-(int)screenShake, (int)screenShake);
            }

            for (int i = 0; i < MaxStars; i++)
            {
                Raylib.DrawCircleV(stars[i].Pos + shakeOffset * 0.3f, stars[i].Size, new Color(200, 215, 255, 190));
            }

            for (int i = 0; i < MaxAsteroids; i++)
            {
                if (!asteroids[i].Active) continue;
                float drawDiam = asteroids[i].Radius * 2.35f;
                Rectangle src = new Rectangle(0, 0, asteroidTex.Width, asteroidTex.Height);
                Rectangle dst = new Rectangle(asteroids[i].Pos.X + shakeOffset.X, asteroids[i].Pos.Y + shakeOffset.Y, drawDiam, drawDiam);
                Vector2 origin = new Vector2(dst.Width / 2.0f, dst.Height / 2.0f);
                Color tint = asteroids[i].HitFlash > 0.0f ? new Color(255, 130, 130, 255) : Color.White;
                Raylib.DrawTexturePro(asteroidTex, src, dst, origin, asteroids[i].Rotation, tint);
            }

            for (int i = 0; i < MaxEnemies; i++)
            {
                if (!enemies[i].Active) continue;
                const float scale = 0.65f;
                Rectangle src = new Rectangle(0, 0, enemyTex.Width, enemyTex.Height);
                Rectangle dst = new Rectangle(enemies[i].Pos.X + shakeOffset.X, enemies[i].Pos.Y + shakeOffset.Y,
                    enemyTex.Width * scale, enemyTex.Height * scale);
                Vector2 origin = new Vector2(dst.Width / 2.0f, dst.Height / 2.0f);
                Color tint = enemies[i].HitFlash > 0.0f ? new Color(255, 140, 140, 255) : Color.White;
                Raylib.DrawTexturePro(enemyTex, src, dst, origin, 0.0f, tint);
            }

            for (int i = 0; i < MaxBullets; i++)
            {
                if (!bullets[i].Active) continue;
                Texture2D tex = bullets[i].FromEnemy ? enemyLaserTex : playerLaserTex;
                const float scale = 0.65f;
                Rectangle src = new Rectangle(0, 0, tex.Width, tex.Height);
                Rectangle dst = new Rectangle(bullets[i].Pos.X + shakeOffset.X, bullets[i].Pos.Y + shakeOffset.Y,
                    tex.Width * scale, tex.Height * scale);
                Vector2 origin = new Vector2(dst.Width / 2.0f, dst.Height / 2.0f);
                Raylib.DrawTexturePro(tex, src, dst, origin, bullets[i].Rotation, Color.White);
            }

            if (!gameOver)
            {
                bool blinkSkip = invulnTimer > 0.0f && ((int)(invulnTimer * 16.0f)) % 2 == 0;
                if (!blinkSkip)
                {
                    const float scale = 0.65f;
                    Rectangle src = new Rectangle(0, 0, shipTex.Width, shipTex.Height);
                    Rectangle dst = new Rectangle(playerPos.X + shakeOffset.X, playerPos.Y + shakeOffset.Y,
                        shipTex.Width * scale, shipTex.Height * scale);
                    Vector2 origin = new Vector2(dst.Width / 2.0f, dst.Height / 2.0f);
                    Raylib.DrawTexturePro(shipTex, src, dst, origin, 0.0f, Color.White);
                }
            }

            for (int i = 0; i < MaxParticles; i++)
            {
                if (!particles[i].Active) continue;
                float alpha = particles[i].Life / particles[i].MaxLife;
                Color c = Raylib.Fade(particles[i].Color, alpha);
                Raylib.DrawCircleV(particles[i].Pos + shakeOffset, particles[i].Size * alpha, c);
            }

            Raylib.DrawText($"PISTEET: {score}", 20, 18, 22, Color.RayWhite);
            Raylib.DrawText($"MATKA: {distanceKm:0.0} km", 20, 44, 20, Color.SkyBlue);
            Raylib.DrawText($"ELAMAT: {Math.Max(0, playerHp)}", ScreenW - 150, 18, 22, Color.Green);

            if (!gameOver && distanceKm < 6.0f)
            {
                Raylib.DrawText("A/D tai Nuolet = Liiku | Valilyonti = Ammu", ScreenW / 2 - 190, ScreenH - 28, 18, Color.LightGray);
            }

            if (gameOver)
            {
                Raylib.DrawRectangle(0, 0, ScreenW, ScreenH, new Color(0, 0, 0, 175));
                Raylib.DrawText("GAME OVER", ScreenW / 2 - 140, ScreenH / 2 - 80, 48, Color.Red);
                Raylib.DrawText($"Lopulliset pisteet: {score}", ScreenW / 2 - 135, ScreenH / 2 - 15, 26, Color.RayWhite);
                Raylib.DrawText($"Kuljettu matka: {distanceKm:0.0} km", ScreenW / 2 - 135, ScreenH / 2 + 18, 22, Color.SkyBlue);
                Raylib.DrawText("Paina [R] aloittaaksesi alusta", ScreenW / 2 - 145, ScreenH / 2 + 65, 22, Color.Yellow);
            }

            Raylib.EndDrawing();
        }

        Raylib.UnloadTexture(shipTex);
        Raylib.UnloadTexture(playerLaserTex);
        Raylib.UnloadTexture(enemyTex);
        Raylib.UnloadTexture(enemyLaserTex);
        Raylib.UnloadTexture(asteroidTex);
        Raylib.UnloadSound(laserSfx);
        Raylib.UnloadSound(hitSfx);
        Raylib.UnloadSound(boomSfx);

        Raylib.CloseAudioDevice();
        Raylib.CloseWindow();
    }
}