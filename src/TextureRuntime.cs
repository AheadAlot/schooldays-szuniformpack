using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using Live2D.Cubism.Rendering;
using Sdk;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PengchengUniform
{
    internal sealed class TextureRuntime : IDisposable
    {
        private sealed class SpriteBinding
        {
            public WeakReference Target;
            public string Resource;
            public Sprite Original;
            public Sprite Applied;
        }
        private sealed class RendererBinding
        {
            public WeakReference Target;
            public string Model;
            public Texture2D Original;
            public Texture2D Applied;
        }
        private readonly SkinCatalog catalog;
        private readonly ManualLogSource logger;
        private readonly bool preprocess;
        private readonly Dictionary<int, SpriteBinding> images = new Dictionary<int, SpriteBinding>();
        private readonly Dictionary<int, RendererBinding> renderers = new Dictionary<int, RendererBinding>();
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly HashSet<string> failedFiles = new HashSet<string>();
        private readonly HashSet<string> unmatchedAtlases = new HashSet<string>();

        public TextureRuntime(SkinCatalog catalog, ManualLogSource logger, bool preprocess)
        {
            this.catalog = catalog;
            this.logger = logger;
            this.preprocess = preprocess;
        }

        public void ObserveSprite(UISprite source, ref Sprite sprite)
        {
            if (source.image == null || sprite == null || string.IsNullOrEmpty(source.url)) return;
            string resource = source.url.Replace('\\', '/');
            if (resource.StartsWith("Textures/", StringComparison.OrdinalIgnoreCase)) resource = resource.Substring(9);
            // Do not interfere with absolute paths or another mod's external textures.
            if (catalog.SizeFix(resource) == null && catalog.BuiltInHeight(resource) <= 0 &&
                !catalog.Entries.Any(e => e.Type != "l2d" && resource == e.Type + "/" + e.Name)) return;
            Prune();
            Sprite original = sprite;
            Sprite replacement = GetReplacement(resource, original);
            if (replacement != null) sprite = replacement;
            images[source.image.GetInstanceID()] = new SpriteBinding {
                Target = new WeakReference(source), Resource = resource, Original = original, Applied = sprite
            };
        }

        public void ObserveModel(L2DModel source)
        {
            if (source.model == null || string.IsNullOrEmpty(source.url)) return;
            Prune();
            foreach (CubismRenderer renderer in source.model.GetComponentsInChildren<CubismRenderer>(true))
            {
                if (renderer.MainTexture == null) continue;
                int id = renderer.GetInstanceID();
                RendererBinding binding;
                if (!renderers.TryGetValue(id, out binding) || binding.Target.Target as CubismRenderer != renderer)
                {
                    binding = new RendererBinding {
                        Target = new WeakReference(renderer), Model = source.url,
                        Original = renderer.MainTexture, Applied = renderer.MainTexture
                    };
                    renderers[id] = binding;
                }
                Apply(renderer, binding);
            }
        }

        private void Apply(CubismRenderer renderer, RendererBinding binding)
        {
            string path = catalog.ResolveL2D(binding.Model, binding.Original.name);
            Texture2D texture = path == null ? null : GetTexture(path, true);
            renderer.MainTexture = texture != null ? texture : binding.Original;
            binding.Applied = renderer.MainTexture;
            if (path == null && catalog.Resolve("l2d", binding.Model) != null &&
                unmatchedAtlases.Add(binding.Model + "/" + binding.Original.name))
                logger.LogWarning("No matching Live2D atlas: " + binding.Model + "/" + binding.Original.name);
        }

        public void Refresh()
        {
            Prune();
            // Restore before destroying owned textures. Never destroy game-owned originals.
            Restore();
            ClearCache();
            foreach (SpriteBinding binding in images.Values)
            {
                UISprite source = binding.Target.Target as UISprite;
                if (source == null || source.image == null || source.image.sprite != binding.Original) continue;
                Sprite sprite = GetReplacement(binding.Resource, binding.Original);
                source.image.sprite = sprite != null ? sprite : binding.Original;
                binding.Applied = source.image.sprite;
            }
            foreach (RendererBinding binding in renderers.Values)
            {
                CubismRenderer renderer = binding.Target.Target as CubismRenderer;
                if (renderer != null && renderer.MainTexture == binding.Original) Apply(renderer, binding);
            }
        }

        private void Restore()
        {
            foreach (SpriteBinding binding in images.Values)
            {
                UISprite source = binding.Target.Target as UISprite;
                if (source != null && source.image != null && source.image.sprite == binding.Applied)
                {
                    // SetSprite would rerun the game's load-completion callback during a UI switch.
                    source.image.sprite = binding.Original;
                    binding.Applied = binding.Original;
                }
            }
            foreach (RendererBinding binding in renderers.Values)
            {
                CubismRenderer renderer = binding.Target.Target as CubismRenderer;
                if (renderer != null && renderer.MainTexture == binding.Applied)
                {
                    renderer.MainTexture = binding.Original;
                    binding.Applied = binding.Original;
                }
            }
        }

        private Sprite GetReplacement(string resource, Sprite original)
        {
            string path = catalog.Resolve(resource);
            if (path != null) return GetSprite(path, original, resource);
            float height = ReferenceHeight(resource);
            return height > 0 ? GetScaledOriginal(original, height) : null;
        }

        private Sprite GetSprite(string path, Sprite original, string resource)
        {
            float height = ReferenceHeight(resource);
            string key = path + "|" + original.GetInstanceID() + "|" + height;
            Sprite sprite;
            if (sprites.TryGetValue(key, out sprite)) return sprite;
            Texture2D texture = GetTexture(path, false);
            if (texture == null) return null;
            // The game renders full-body portraits at native size, so a texture's pixel height
            // decides the on-screen height. Normalize family members to the reference height.
            float pixelsPerUnit = height > 0 ? original.pixelsPerUnit * texture.height / height : original.pixelsPerUnit;
            Vector2 pivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot,
                pixelsPerUnit, 0, SpriteMeshType.FullRect, original.border);
            sprite.name = "PengchengUniform: " + Path.GetFileNameWithoutExtension(path);
            sprites.Add(key, sprite);
            return sprite;
        }

        private Sprite GetScaledOriginal(Sprite original, float height)
        {
            if (original.rect.height <= 0) return null;
            float scale = original.rect.height / height;
            if (Mathf.Abs(scale - 1f) < 0.0001f) return null;
            string key = "original|" + original.GetInstanceID() + "|" + height;
            Sprite sprite;
            if (sprites.TryGetValue(key, out sprite)) return sprite;
            Vector2 pivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
            sprite = Sprite.Create(original.texture, original.rect, pivot, original.pixelsPerUnit * scale,
                0, SpriteMeshType.FullRect, original.border);
            sprite.name = "PengchengUniform: scaled " + original.name;
            sprites.Add(key, sprite);
            return sprite;
        }

        private float ReferenceHeight(string resource)
        {
            string fix = catalog.SizeFix(resource);
            if (fix != null)
            {
                Texture2D texture = GetTexture(fix, false);
                if (texture != null) return texture.height;
            }
            return catalog.BuiltInHeight(resource);
        }

        private Texture2D GetTexture(string path, bool live2D)
        {
            string key = path + (live2D ? "|l2d" : "|sprite");
            Texture2D texture;
            if (textures.TryGetValue(key, out texture)) return texture;
            if (failedFiles.Contains(key)) return null;
            texture = null;
            try
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
                    throw new InvalidDataException("Invalid PNG");
                if (live2D && preprocess)
                {
                    Color32[] pixels = texture.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                        if (pixels[i].a < 3) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
                    texture.SetPixels32(pixels);
                }
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                texture.name = Path.GetFileNameWithoutExtension(path);
                texture.Apply(false, true);
                textures.Add(key, texture);
                return texture;
            }
            catch (Exception ex)
            {
                if (texture != null) Object.Destroy(texture);
                failedFiles.Add(key);
                logger.LogWarning("Texture load failed; keeping original: " + path + ": " + ex.Message);
                return null;
            }
        }

        private void Prune()
        {
            foreach (int key in images.Where(p => {
                UISprite source = p.Value.Target.Target as UISprite;
                return source == null || source.image == null;
            }).Select(p => p.Key).ToArray()) images.Remove(key);
            foreach (int key in renderers.Where(p => p.Value.Target.Target as CubismRenderer == null)
                .Select(p => p.Key).ToArray()) renderers.Remove(key);
        }

        private void ClearCache()
        {
            foreach (Sprite sprite in sprites.Values) Object.Destroy(sprite);
            foreach (Texture2D texture in textures.Values) Object.Destroy(texture);
            sprites.Clear();
            textures.Clear();
            failedFiles.Clear();
            unmatchedAtlases.Clear();
        }

        public void Dispose()
        {
            Restore();
            ClearCache();
            images.Clear();
            renderers.Clear();
        }
    }
}
