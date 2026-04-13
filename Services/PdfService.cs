using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;

namespace StudyHelper.API.Services
{
    public class PdfService
    {
        public string ExtractTextFromPdf(Stream pdfStream)
        {
            using var reader = new PdfReader(pdfStream);
            using var pdf = new PdfDocument(reader);

            string text = "";

            for (int i = 1; i <= pdf.GetNumberOfPages(); i++)
            {
                text += PdfTextExtractor.GetTextFromPage(pdf.GetPage(i));
            }

            return text;
        }
    }
}