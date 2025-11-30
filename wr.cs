using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Collections.Generic;

namespace Thex7.Words
{
	internal sealed class WordRecognition
	{
		public static byte[] symbols = { 134, 135, 144, 151, 152, 158, 159, 166, 167, 176, 183, 184, 190 };
		public static void ShowMember (Type p)
		{
			MemberInfo[] members = p.GetMembers();
			foreach (MemberInfo m in members)
				Console.WriteLine(m);
		}
		public static void IncreaseId (byte[] id)
		{
			byte max = 255;
			if (id[0] < max)
				id[0] = (byte)(id[0] + 1);
			else if (id[1] < max)
			{
				id[1] = (byte)(id[1] + 1);
				id[0] = 0;
			}
			else if (id[2] < max)
			{
				id[2] = (byte)(id[2] + 1);
				id[1] = 0;
				id[0] = 0;
			}
			else
			{
				id[0] = 0;
				id[1] = 0;
				id[2] = 0;
			}
		}
		public static bool CompareWords (byte[] word, byte[] other, int size)
		{
			bool isEqual = false;
			for (int position = 0; position < size; position++)
			{

				int difference = Math.Abs(word[position] - other[position]);
				isEqual = difference == 32 || difference == 0;
				if (!isEqual)
					break;
			}
			return isEqual;
		}
		public static bool isNotASymbol (byte charCode)
		{
			bool isASymbol = true;
			for (sbyte place = 0; place < symbols.Length; place++)
			{
				if (isASymbol = (symbols[place] == charCode))
					break;
			}
			return !isASymbol;
		}
		public static int WordId (FileStream knewIt, byte[] Group, int size)
		{
			int wId = -1;
			if (knewIt.Length > 3)
			{
				long origin = knewIt.Position;
				knewIt.Position = 3;
				// Console.WriteLine("Ready!");
				byte[] localGroup = new byte[800];
				byte[] id = new byte[3];
				// int totalOfWord = id[0] + 256 * id[1] + id[2] * 65536;
				// Console.WriteLine("They are {0} words:", totalOfWord);
				// Read id
				int readed = knewIt.Read(id, 0, id.Length);
				while (readed == 3)
				{
					long initial = knewIt.Position;
					// Read Word
					readed = knewIt.Read(localGroup, 0, localGroup.Length);
					int spaceIndex = Array.IndexOf<byte>(localGroup, 0x20);
					if (spaceIndex != -1)
					{
						if (spaceIndex == size)
						{
							if (CompareWords(localGroup, Group, size))
							{
								wId = id[0] + 256 * id[1] + id[2] * 65536;
								break;
							}
						}
					}
					else
						spaceIndex = 0;
					knewIt.Position = initial + spaceIndex + 1;
					// Read id
					readed = knewIt.Read(id, 0, id.Length);
				}
				// origin retored
				knewIt.Position = origin;
			}
			return wId;
		}
		internal static void Main (params string[] Arguments)
		{
			FileStream toLearn = File.Open(@".\toLearn.txt", FileMode.Open);
			FileStream knowleges = File.Open(@".\learned.kn", FileMode.OpenOrCreate);
			// the writing:
			byte[] id = new byte[3];
			// data of header:
			knowleges.Position = 0;
			knowleges.Read(id, 0, id.Length);
			knowleges.Position = 0;
			knowleges.Write(id, 0, id.Length);

			/*Console.Title = "View the knowleges:";
			Console.Read();
			if (knowleges.Length > 3)
			{
				byte[] rawContent = new byte[800];
				int totalOfWord = id[0] + 256 * id[1] + id[2] * 65536;
				Console.WriteLine("They are {0} words:", totalOfWord);
				// Read id
				int readed = knowleges.Read(id, 0, id.Length);
				while (readed == 3)
				{
					long initial = knowleges.Position;
					Console.Write("Code id ({0}): ", id[0] + 256 * id[1] + id[2] * 65536);
					// Read Word
					readed = knowleges.Read(rawContent, 0, rawContent.Length);
					int indexOfSpace = Array.IndexOf<byte>(rawContent, 0x20);
					if (indexOfSpace != -1)
					{
						Console.WriteLine(Encoding.UTF8.GetString(rawContent, 0, indexOfSpace));
					}
					else
						indexOfSpace = 0;
					knowleges.Position = initial + indexOfSpace + 1;
					// Read id
					readed = knowleges.Read(id, 0, id.Length);
				}
			}
			else
				Console.WriteLine("There are no words :(");*/
			// Continue there..
			knowleges.Position = knowleges.Length;
			Console.Title = "Increase the Knowleges..";
			byte[] rawContent = new byte[450],
			content = new byte[800];
			int cindex = 0;
			int readed = toLearn.Read(rawContent, 0, rawContent.Length);
			int newWordsCount = 0;
			byte unit;
			bool start = true;
			while (readed != 0)
			{
				for (int index = 0; index < readed; index++)
				{
					unit = rawContent[index];
					if ((unit >= 97 && unit <= 122) || (unit >= 65 && unit <= 90))
					{
						if (start)
						{
							start = false;
							cindex = 0;
						}
						// Adding chars
						content[cindex] = unit;
						cindex++;
					}
					else if (unit == 195)
					{
						if ((index + 1) < readed)
						{
							unit = rawContent[index + 1];
							if ((unit > 128 && unit < 192) && isNotASymbol(unit))
							{
								if (start)
								{
									start = false;
									cindex = 0;
								}
								// Adding chars
								content[cindex++] = 195;
								content[cindex] = unit;
								cindex++;
								index += 1;
							}
						}
					}
					else if (!start)
					{
						start = true;
						if (WordId(knowleges, content, cindex) == -1)
						{
							newWordsCount++;
							knowleges.Write(id, 0, id.Length);
							IncreaseId(id);
							// Adding the word
							knowleges.Write(content, 0, cindex);
							knowleges.WriteByte(0x20);
						}
					}
				}
				readed = toLearn.Read(rawContent, 0, rawContent.Length);
			}
			if (!start)
			{
				start = true;
				if (WordId(knowleges, content, cindex) == -1)
				{
					newWordsCount++;
					knowleges.Write(id, 0, id.Length);
					IncreaseId(id);
					// Adding the word
					knowleges.Write(content, 0, cindex);
					knowleges.WriteByte(0x20);
				}
			}
			Console.WriteLine("They are {0} words plus..", newWordsCount);

			knowleges.Position = 0;
			knowleges.Write(id, 0, id.Length);
			knowleges.Position = knowleges.Length;
			// The relative end
			if (newWordsCount != 0 && !start)
				knowleges.WriteByte(0x20);
			
			/*string word = "áÆÇÐ×ØÞßæçð÷øþ"; // 129
			
			word = "ÀÁÂÃÄÅÈÉÊËÌÍÎÏÑÒÓÔÕÖÙÚÛÜÝ";
			
			byte[] allBytes = Encoding.UTF8.GetBytes(word);

			word = "àáâãäåèéêëìíîïñòóôõöùúûüýÿ";
			
			byte[] second = Encoding.UTF8.GetBytes(word);
			for (int myPosition = 0; myPosition < allBytes.Length; myPosition += 2)
			{
				// 195 is the first common byte
				if (allBytes[myPosition] != 195 || second[myPosition] != 195)
				{
					Console.WriteLine("is not common in {0} position", myPosition);
					break;
				}
				Console.WriteLine("{0} - {1} = {2}", allBytes[myPosition + 1], second[myPosition + 1], allBytes[myPosition + 1] - second[myPosition + 1]);
			}*/
			knowleges.Flush();
			knowleges.Close();
			toLearn.Close();
			// ShowMember(typeof(Spam<byte>));
		}
	}
}