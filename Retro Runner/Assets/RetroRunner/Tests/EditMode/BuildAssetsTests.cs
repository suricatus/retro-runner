using NUnit.Framework;
using RetroRunner.World;
using UnityEngine;

namespace RetroRunner.Tests
{
    /// <summary>
    /// O que o jogo carrega por código precisa existir como arquivo em Resources, senão não vai
    /// para o build (no Editor tudo funciona e o erro só aparece no jogo compilado).
    /// </summary>
    public class BuildAssetsTests
    {
        [TestCase(Placeholder.LitMaterialPath, "Universal Render Pipeline/Lit")]
        [TestCase(Placeholder.UnlitMaterialPath, "Universal Render Pipeline/Unlit")]
        public void PlaceholderMaterialsAreInResources(string path, string shaderName)
        {
            var material = Resources.Load<Material>(path);
            Assert.IsNotNull(material, $"Resources/{path} não existe: use Retro Runner > Aplicar configurações do projeto");
            Assert.AreEqual(shaderName, material.shader.name);
        }

        [Test]
        public void SkyShaderIsInResources()
        {
            Assert.IsNotNull(Resources.Load<Shader>(WorldEnvironment.SkyShaderPath));
        }
    }
}
