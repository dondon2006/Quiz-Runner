using UnityEngine;

public class AnswerGate : MonoBehaviour
{
    public bool isCorrect;
    public QuizManager manager;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            manager.OnAnswered(isCorrect);
    }
}