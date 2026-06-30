using System;
using System.IO;
using System.Text;
using System.Reflection;

namespace Thex7.Words
{
	internal unsafe sealed class WordRecognition
	{
		public static bool CompareWordsH (byte* word, byte[] other, int offset, int nextOffset, int size)
		{
			bool isEqual = true;
			int dif;
			int position = 0;
			for (; position < size && isEqual; position++)
			{
				dif = Math.Abs(*(word + position + offset) - other[position + nextOffset]);
				isEqual = dif == 32 || dif == 0;
			}
			return isEqual;
		}
		public static bool CompareWords (byte* word, byte* other, int offset, int nextOffset, int size)
		{
			bool isEqual = true;
			int dif;
			int position = 0;
			for (; position < size && isEqual; position++)
			{
				dif = Math.Abs(*(word + position + offset) - *(other + position + nextOffset));
				isEqual = dif == 32 || dif == 0;
			}
			return isEqual;
		}
		public static unsafe bool isNotASymbol (byte charCode)
		{
			bool isASymbol = true;
			fixed (byte* symbol = new byte[13]{ 134, 135, 144, 151, 152, 158, 159, 166, 167, 176, 183, 184, 190 })
			{
				for (sbyte place = 0; place < 13 &&
					!(isASymbol = *(symbol + place) == charCode);
					place++);
			}
			return !isASymbol;
		}
		public static int IndexOfWhiteSpace (byte* dat, int start, int size)
		{
			int spIndex = -1;

			for (; start < size; start = -(~start))
				if (*(dat + start) == 0x20)
					return start;

			return spIndex;
		}
		public static int getWordId (FileStream knewIt, byte[] Group, int startFrom, int size, int* rs)
		{
			int wId = -1;
			if (knewIt.Length > 4)
			{
				long origin = knewIt.Position;
				knewIt.Position = 4; // p (Hint)
				// 16.15625 Mb = 16941056 bytes
				byte[] localGroup = new byte[16941056];
				// min = 128, max = 32768
				int readSpeed = *rs;
				double delay;
				// load id, content and jump symmbol
				int readed = knewIt.Read(localGroup, 0, (readSpeed << 9) + (readSpeed << 2) + readSpeed);
				int getting;
				int ln;
				fixed (byte* local = localGroup)
				{
					while (readed > 0)
					{
						// Read Word
						// p + readed
						int spaceIndex = IndexOfWhiteSpace(local, getting = 4, readed);
						// p + readed [+ (spaceIndex + 1) = m]
						while (spaceIndex > -1)
						{
							ln = spaceIndex - getting;
							if (ln == size)
							{
								if (CompareWordsH(local, Group, getting, startFrom, size))
								{
									wId = *(local + getting - 4) + 
									(*(local + getting - 3) << 8) +
									(*(local + getting - 2) << 16) +
									(*(local + getting - 1) << 24);
									break;
								}
							}
							ln = IndexOfWhiteSpace(local, getting = spaceIndex + 5, readed);
							if (ln == -1)
								knewIt.Position += 1 + spaceIndex - readed;
							spaceIndex = ln;
						}
						if(wId > -1) break;
						// load id, content and jump symmbol
						delay = DateTime.Now.TimeOfDay.TotalMilliseconds;
						readed = knewIt.Read(localGroup, 0, (readSpeed << 9) + (readSpeed << 2) + readSpeed);
						delay = DateTime.Now.TimeOfDay.TotalMilliseconds - delay;
						// Increase or reduce Speed:
						if (delay < 1350 && readSpeed < 32768)
							readSpeed++;
						else if (delay > 1500 && readSpeed > 128)
							readSpeed--;
					}
				}
				*rs = readSpeed;
				// origin retored
				knewIt.Position = origin;
			}
			return wId;
		}
		public static int AdjustGroup (FileStream knewIt, byte* Group, int startFrom, int end, int* rs, int* adjustRes)
		{
			int wCount = 0;
			int starting = 0;
			if (knewIt.Length > 4)
			{
				long origin = knewIt.Position;
				// 16.15625 Mb = 16941056 bytes
				byte[] localGroup = new byte[16941056];
				// min = 128, max = 32768
				int readSpeed = *rs;
				
				double delay;

				int readed;
				int getting;
				int ln;
				int size;
				bool isPresent = false;

				fixed (byte* local = localGroup)
				{
					starting = startFrom + 4;
					int indexOfSpace = IndexOfWhiteSpace(Group, starting, end);
					while (indexOfSpace > -1)
					{
						size = indexOfSpace - startFrom - 4;
						knewIt.Position = 4; // p (Hint)
						// load id, content and jump symmbol
						readed = knewIt.Read(localGroup, 0, (readSpeed << 9) + (readSpeed << 2) + readSpeed);
						while (readed > 0)
						{
							// Read Word
							// p + readed
							int spaceIndex = IndexOfWhiteSpace(local, getting = 4, readed);
							// p + readed [+ (spaceIndex + 1) = m]
							while (spaceIndex > -1)
							{
								ln = spaceIndex - getting;
								if (ln == size)
								{
									if (CompareWords(local, Group, getting, startFrom + 4, size))
									{
										isPresent = true;
										break;
									}
								}
								ln = IndexOfWhiteSpace(local, getting = spaceIndex + 5, readed);
								if (ln == -1)
									knewIt.Position += 1 + spaceIndex - readed;
								spaceIndex = ln;
							}
							if (isPresent) break;
							// load id, content and jump symmbol
							delay = DateTime.Now.TimeOfDay.TotalMilliseconds;
							readed = knewIt.Read(localGroup, 0, (readSpeed << 9) + (readSpeed << 2) + readSpeed);
							delay = DateTime.Now.TimeOfDay.TotalMilliseconds - delay;
							// Increase or reduce Speed:
							if (delay < 1350 && readSpeed < 32768)
								readSpeed++;
							else if (delay > 1500 && readSpeed > 128)
								readSpeed--;
						}
						if(!isPresent)
						{
							wCount = *(Group + starting - 4) + (*(Group + starting - 3) << 8) +
							(*(Group + starting - 2) << 16) + (*(Group + starting - 1) << 24);
							// Applied Group
							size += startFrom + 4;
							for (getting = startFrom + 4; getting < size; getting++)
							{
								*(Group + starting) = *(Group + getting);
								starting = -(~starting);
							}
							wCount = -(~wCount);
							*(Group + starting) = 0x20;

							*(Group + starting + 1) = (byte)(wCount & 255);
							*(Group + starting + 2) = (byte)((wCount >> 8) & 255);
							*(Group + starting + 3) = (byte)((wCount >> 16) & 255);
							*(Group + starting + 4) = (byte)((wCount >> 24) & 255);
							starting += 5;
						}
						isPresent = false;
						startFrom = indexOfSpace + 1;
						indexOfSpace = IndexOfWhiteSpace(Group, startFrom + 4, end);
					}
					*adjustRes = starting - 4;
				}
				*rs = readSpeed;
				// origin retored
				knewIt.Position = origin;
			}
			else
				wCount = -1;
			return wCount;
		}
		internal static void Main (params string[] Arguments)
		{
			FileStream toLearn = File.Open(@".\networkText.txt", FileMode.Open);
			FileStream knowleges = File.Open(@".\learned.kn", FileMode.OpenOrCreate);
			// Typing:
			// 8388608 + 4 + 6352896
			// 8 Mb + 4 bytes + 6.05859375 Mb = 
			byte[] rawContent = new byte[14741508];
			// data of header:
			knowleges.Position = 0;
			knowleges.Read(rawContent, 0, 4);
			knowleges.Position = 0;
			knowleges.Write(rawContent, 0, 4);
			// min = 64, max = 8192
			short kilobytes = 64;
			// min = 1, max = 12288
			short wordsCountSpeed = 1;
			// (wordsCountSpeed << 9) + (wordsCountSpeed << 2) + wordsCountSpeed | this is the operation:-]
			// Continue there..
			knowleges.Position = knowleges.Length;
			Console.ForegroundColor = ConsoleColor.Gray;
			Console.CursorVisible = false;
			int cursorTop = Console.CursorTop;
			int maxRawSize = 8388612;
			int writingBytesSpeed;
			Console.Title = "Increasing Knowleges..";
			int cindex = 0,
				started = 0,
				rawIndex,
				readed = toLearn.Read(rawContent, 4, kilobytes << 0xa),
				newWordsCount = 0,
				total = 0;
			bool start = true;
			byte dt;
			double time;
			int comp = 128;
			int* speedOfComp = &comp;
			int rel = 0;
			int* adjustRes = &rel;
			int mode;
			fixed (byte* unit = rawContent)
			{
				total = newWordsCount = *unit + (*(unit + 1) << 8) + (*(unit + 2) << 16) + (*(unit + 1) << 24);
				writingBytesSpeed = wordsCountSpeed + (wordsCountSpeed << 2) + (wordsCountSpeed << 9);

				while (readed > 0)
				{
					for (rawIndex = 0; rawIndex < readed; rawIndex++)
					{
						dt = *(unit + rawIndex + 4);
						if (((dt > 96 && dt < 123) || (dt > 64 && dt < 91)) || dt == 39)
						{
							if (start)
							{
								*(unit + maxRawSize + 4 + cindex) = (byte)(newWordsCount & 255);

								*(unit + maxRawSize + 5 + cindex) = (byte)((newWordsCount >> 8) & 255);

								*(unit + maxRawSize + 6 + cindex) = (byte)((newWordsCount >> 16) & 255);

								*(unit + maxRawSize + 7 + cindex) = (byte)((newWordsCount >> 24) & 255);
								
								start = false;
								started = maxRawSize + cindex + 8;
								newWordsCount = -(~newWordsCount);
								cindex += 4;
							}
							if ((4 + cindex + maxRawSize - started) < 512)
							{
								// Add char
								*(unit + maxRawSize + 4 + cindex) = dt;
								cindex = -(~cindex);
							}
						}
						else if (dt == 195)
						{
							if ((rawIndex + 1) < readed)
							{
								dt = *(unit + rawIndex + 5);
								if ((dt > 128 && dt < 192) && isNotASymbol(dt))
								{
									if (start)
									{
										*(unit + maxRawSize + 4 + cindex) = (byte)(newWordsCount & 255);

										*(unit + maxRawSize + 5 + cindex) = (byte)((newWordsCount >> 8) & 255);
										
										*(unit + maxRawSize + 6 + cindex) = (byte)((newWordsCount >> 16) & 255);

										*(unit + maxRawSize + 7 + cindex) = (byte)((newWordsCount >> 24) & 255);
										start = false;
										started = maxRawSize + cindex + 8;

										newWordsCount = -(~newWordsCount);
										cindex += 4;
									}
									if ((4 + cindex + maxRawSize - started) < 510)
									{
										// Add char
										*(unit + maxRawSize + 4 + cindex) = 195;
										*(unit + maxRawSize + 5 + cindex) = dt;
										cindex += 2;
										rawIndex = -(~rawIndex);
									}
								}
							}
						}
						else if (!start)
						{
							*(unit + maxRawSize + 4 + cindex) = 0x20;
							start = true;
							if (!((writingBytesSpeed - cindex) > 517))
							{
								mode = AdjustGroup(knowleges, unit, maxRawSize + 4, maxRawSize + 5 + cindex, speedOfComp, adjustRes);
								time = DateTime.Now.TimeOfDay.TotalMilliseconds;
								if (mode == -1)
								{
									// Add blocks of unique word
									knowleges.Write(rawContent, maxRawSize + 4, cindex + 1);
									time = DateTime.Now.TimeOfDay.TotalMilliseconds - time;
								}
								else if (mode > 0)
								{
									knowleges.Write(rawContent, maxRawSize + 4, *adjustRes - maxRawSize - 4);
									time = DateTime.Now.TimeOfDay.TotalMilliseconds - time;
									newWordsCount = mode;
								}
								else
									newWordsCount = *(unit + maxRawSize + 4) + (*(unit + maxRawSize + 5) << 8) +
									(*(unit + maxRawSize + 6) << 16) + (*(unit + maxRawSize + 7) << 24);
								// Increase or reduce Speed:
								if (time < 1350 && wordsCountSpeed < 12288)
									wordsCountSpeed++;
								else if (time > 1500 && wordsCountSpeed > 1)
									wordsCountSpeed--;
								writingBytesSpeed = wordsCountSpeed + (wordsCountSpeed << 2) + (wordsCountSpeed << 9);
								cindex = 0;
							}
							else cindex = -(~cindex);
						}
					}
					time = DateTime.Now.TimeOfDay.TotalMilliseconds;
					readed = toLearn.Read(rawContent, 4, kilobytes << 0xa);
					time = DateTime.Now.TimeOfDay.TotalMilliseconds - time;
					// Increase or reduce Speed:
					if (time < 1350 && kilobytes < 8192)
						kilobytes++;
					else if (time > 1500 && kilobytes > 64)
						kilobytes--;
					Console.CursorTop = cursorTop;
					Console.CursorLeft = 0;
					Console.WriteLine("From {0}Kb to {1}Kb | {3}Kb/{2}s                              ",
						(double)toLearn.Position / 1024d, (double)toLearn.Length / 1024d,
						(float)(time / 1000d), kilobytes );
				}
				if (cindex > 0)
				{
					if (!start)
						*(unit + maxRawSize + 4 + cindex) = 0x20;
						
					mode = AdjustGroup(knowleges, unit, maxRawSize + 4, maxRawSize + 5 + cindex, speedOfComp, adjustRes);
					if (mode == -1)
						// Add blocks of unique word
						knowleges.Write(rawContent, maxRawSize + 4, cindex + 1);
					else if (mode > 0)
						knowleges.Write(rawContent, maxRawSize + 4, *adjustRes - maxRawSize - 4);
					else
						newWordsCount = *(unit + maxRawSize + 4) + (*(unit + maxRawSize + 5) << 8) +
						(*(unit + maxRawSize + 6) << 16) + (*(unit + maxRawSize + 7) << 24);
				}
				*unit = (byte)(newWordsCount & 255);
				*(unit + 1) = (byte)((newWordsCount >> 8) & 255);
				*(unit + 2) = (byte)((newWordsCount >> 16) & 255);
				*(unit + 3) = (byte)((newWordsCount >> 24) & 255);
			}
			Console.ForegroundColor = ConsoleColor.Green;
			Console.WriteLine("They are {0} words plus..\r\n", newWordsCount - total);
			Console.ResetColor();
			Console.CursorVisible = true;
			// Update total of words
			knowleges.Position = 0;
			// setting data of Header
			knowleges.Write(rawContent, 0, 4);
			knowleges.Flush();
			knowleges.Close();
			toLearn.Close();
			/*Spanish Explanation:
				Este es el conjunto de datos originales para la elaboración de Word Recognition con
				esta fecha Sun 06/21/2026. Esto servirá para la futura generación del modelo de IA
				que se hará para realizar tareas y cumplir con objetivos.*/
			// string word = "áÆÇÐ×ØÞßæçð÷øþ"; // 129

			// word = "ÀÁÂÃÄÅÈÉÊËÌÍÎÏÑÒÓÔÕÖÙÚÛÜÝ";

			// byte[] allBytes = Encoding.UTF8.GetBytes(word);
			// word = "àáâãäåèéêëìíîïñòóôõöùúûüýÿ";

			// byte[] second = Encoding.UTF8.GetBytes(word);
			// for (int myPosition = 0; myPosition < allBytes.Length; myPosition += 2)
			// {
			// 	// 195 is the first common byte
			// 	if (allBytes[myPosition] != 195 || second[myPosition] != 195)
			// 	{
			// 		Console.WriteLine("is not common in {0} position", myPosition);
			// 		break;
			// 	}
			// 	Console.WriteLine("{0} - {1} = {2}", allBytes[myPosition + 1], second[myPosition + 1], allBytes[myPosition + 1] - second[myPosition + 1]);
			// }
			// ShowMember(typeof(TimeSpan));
		}
	}
}