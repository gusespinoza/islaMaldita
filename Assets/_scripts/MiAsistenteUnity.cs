using UnityEngine;
using HardCodeDev.SimpleOllamaUnity;

public class MiAsistenteUnity : MonoBehaviour
{
    private async void Start()
    {
        // 1. Configura el cliente de Ollama
        var ollama = new Ollama(new OllamaConfig(
            modelName: "qwen2.5-coder:7b", // Usa el modelo que ya descargaste
            systemPrompt: "Eres un experto programador de videojuegos en Unity con C#. Ayuda con código, arquitectura y diseño de mecánicas."
        ));

        // 2. Envía un prompt y espera la respuesta
        var response = await ollama.SendMessage(new OllamaRequest(
            userPrompt: "¿Cómo puedo hacer que un personaje se mueva con el teclado en Unity?"
        ));

        // 3. Muestra la respuesta en la consola de Unity
        Debug.Log("Respuesta de la IA: " + response);
    }
}