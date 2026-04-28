using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

class Program
{
    private static readonly int dimension = 90000000;
    private static readonly int threadnum = 30;
    private static int[] array;
    private static Thread[] threads = new Thread[threadnum];
    private static int threadCount = 0;
    private static readonly object lockerForCount = new object();
    private static readonly object lockerForMin = new object();
    private static int min = int.MaxValue, index = -1;
    static void Main(string[] args)
    {
        //Console.WriteLine("Головний потік розпочав роботу");
        Stopwatch stopwatch = new Stopwatch();
        FillArray();
        stopwatch.Start();        
        ParallelMin();
        stopwatch.Stop();
        Console.WriteLine($"Знайдено мінімум масиву: {min} з індексом: {index} за {stopwatch.ElapsedMilliseconds} мілісекунд. ");
        //Console.WriteLine("Головний потік закінчив роботу");
    }

    static private void FillArray()
    {
        Random rand = new Random();
        array = new int[dimension];
        for (int i = 0; i < dimension; i++)
        {
            array[i] = rand.Next() + 1;
        }
        int randomIndex = rand.Next(0, array.Length);
        array[randomIndex] *= -1;

        Console.WriteLine($"Створено масив з рандомними додатніми числами. Рандомне число позначене від'ємним, його індекс: {randomIndex}; значення: {array[randomIndex]}");
    }
    static private void ParallelMin()
    {
        int elementsInThread = dimension / threadnum;
        int ostacha = dimension % threadnum;
        int startIndex, lastIndex;

        for (int i = 0; i < threads.Length; i++)
        {
            if (i == 0)
            {
                startIndex = 0;
                lastIndex = elementsInThread + ostacha;
            }
            else
            {
                startIndex = (i * elementsInThread) + ostacha;
                lastIndex = startIndex + elementsInThread;
            }
            threads[i] = new Thread(StarterThread);
            threads[i].Start(new Bound(startIndex, lastIndex));
        }

        lock (lockerForCount)
        {
            while (threadnum > threadCount)
            {
                Monitor.Wait(lockerForCount);
            }
        }
    }
    static private int[] PartMin(int startIndex, int lastIndex)
    {
        int min = array[startIndex];
        int index = startIndex;
        for (int i = startIndex + 1; i < lastIndex; i++)
        {
            if (array[i] < min)
            {
                min = array[i];
                index = i;
            }
        }
        return new int[2] { min, index };
    }
    static private void StarterThread(object param)
    {
        if (param is Bound)
        {
            int[] minAndIndex = PartMin(((Bound)param).StartIndex, ((Bound)param).FinishIndex);

            CollectMin(minAndIndex);
            IncCount();
        }

    }
    static private void CollectMin(int[] minAndIndex)
    {
        lock (lockerForMin)
        {
            if (minAndIndex[0] < min)
            {
                min = minAndIndex[0];
                index = minAndIndex[1];
            }
        }
        
    }
    static private void IncCount()
    {
        lock (lockerForCount)
        {
            threadCount++;
            Monitor.Pulse(lockerForCount);
        }
    }
}
class Bound
{
    public Bound(int startIndex, int finishIndex)
    {
        StartIndex = startIndex;
        FinishIndex = finishIndex;
    }

    public int StartIndex { get; set; }
    public int FinishIndex { get; set; }
}