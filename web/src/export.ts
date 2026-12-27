export async function download(format:string, heading:string, rows:string[][],filename="Delivery",resources?:string[][]){
  if(format==='Excel'){
    const {default:Excel}=await import('exceljs');
    const book=new Excel.Workbook();
    const sheet=book.addWorksheet('Delivery',{views:[{state:'frozen',ySplit:1}]});
    sheet.addRows(rows);
    if(filename!=='Delivery'){
      const context=book.addWorksheet('Summary');
      context.getColumn(1).width=100;
      context.addRow([heading]);
      if(resources){
        const staff=book.addWorksheet('Utilization',{views:[{state:'frozen',ySplit:1}]});
        staff.addRows(resources);
        staff.columns.forEach(col=>col.width=28);
        staff.getRow(1).font={bold:true};
        context.addRow(['Projects',rows.length-1]);
        context.addRow(['Utilization includes all team work for active non-viewers with positive weekly capacity.']);
      }else context.addRow(filename.startsWith('Product-')?['Linked projects',rows.length-3]:['Areas',rows.length-1]);
    }
    sheet.columns.forEach((col,i)=>{col.width=[38,32,24,16,14,16,18,16][i];});
    if(resources){sheet.getColumn(8).width=68;sheet.getColumn(8).alignment={wrapText:true};}
    sheet.getRow(1).eachCell(cell=>{
      cell.font={bold:true,color:{argb:'FFFFFFFF'}};
      cell.fill={type:'pattern',pattern:'solid',fgColor:{argb:'FF096856'}};
    });
    sheet.autoFilter='A1:H1';
    const url=URL.createObjectURL(new Blob([await book.xlsx.writeBuffer()],{
      type:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'}));
    const link=document.createElement('a');
    link.href=url;link.download=filename+'.xlsx';link.click();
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
    ]}).download(filename+'.pdf');
  }
}
