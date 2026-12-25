export async function download(format:string, heading:string, rows:string[][]){
  if(format==='Excel'){
    const {default:Excel}=await import('exceljs');
    const book=new Excel.Workbook();
    const sheet=book.addWorksheet('Delivery',{views:[{state:'frozen',ySplit:1}]});
    sheet.addRows(rows);
    sheet.columns.forEach((col,i)=>{col.width=[38,32,24,16,14,16,18,16][i];});
    sheet.getRow(1).eachCell(cell=>{
      cell.font={bold:true,color:{argb:'FFFFFFFF'}};
      cell.fill={type:'pattern',pattern:'solid',fgColor:{argb:'FF096856'}};
    });
    sheet.autoFilter='A1:H1';
    const url=URL.createObjectURL(new Blob([await book.xlsx.writeBuffer()],{
      type:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'}));
    const link=document.createElement('a');
    link.href=url;link.download='Delivery.xlsx';link.click();
    setTimeout(()=>URL.revokeObjectURL(url),30000);
  }else{
    // Bundled browser distribution contains the PDF renderer and embedded fonts.
    // @ts-ignore pdfmake browser bundle has no declarations
    const pdf=(await import('pdfmake/build/pdfmake')).default;
    // @ts-ignore embedded Roboto font data
    const fonts=(await import('pdfmake/build/vfs_fonts')).default;
    pdf.addVirtualFileSystem(fonts);
    pdf.createPdf({pageOrientation:'landscape',defaultStyle:{fontSize:9},content:[
      {text:heading,fontSize:17,bold:true,color:'#096856',margin:[0,0,0,15]},
      {table:{headerRows:1,widths:['*',120,85,66,50,65,55,50],
        body:[rows[0].map(text=>({text,bold:true,color:'white',fillColor:'#096856'})),...rows.slice(1)]},
        layout:'lightHorizontalLines'}
    ]}).download('Delivery.pdf');
  }
}
