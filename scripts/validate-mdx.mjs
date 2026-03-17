import { compile } from '@mdx-js/mdx';
import remarkGfm from 'remark-gfm';
import rehypeSlug from 'rehype-slug';
import rehypeAutolinkHeadings from 'rehype-autolink-headings';

/**
 * MDX 内容验证脚本
 * 使用与 xiaokeer-discover Velite 相同的解析引擎验证 MDX 内容
 * 从 xiaokeer-discover 项目的 validate-mdx.mjs 拷贝并修改，支持 stdin 读取
 *
 * 使用方式：
 *   1. 命令行参数：node validate-mdx.mjs "<mdx-content>"
 *   2. 标准输入：echo "<mdx-content>" | node validate-mdx.mjs --stdin
 *
 * 返回值：
 *   成功: 退出码 0，输出 "OK"
 *   失败: 退出码 1，输出 JSON 格式的错误信息
 *
 * 输出格式：
 *   成功: OK
 *   失败: {"success": false, "error": "错误信息"}
 */

async function validateMdx(content) {
  try {
    // 使用与 Velite 相同的插件配置
    const compiled = await compile(content, {
      remarkPlugins: [remarkGfm],
      rehypePlugins: [
        rehypeSlug,
        [rehypeAutolinkHeadings, { behavior: 'wrap' }],
      ],
      development: false,
    });

    return { success: true, error: null };
  } catch (error) {
    return {
      success: false,
      error: error.message || 'Unknown validation error',
    };
  }
}

/**
 * 从标准输入读取内容
 * @returns {Promise<string>} 读取到的内容
 */
async function readFromStdin() {
  return new Promise((resolve, reject) => {
    let data = '';
    process.stdin.setEncoding('utf8');
    process.stdin.on('data', (chunk) => {
      data += chunk;
    });
    process.stdin.on('end', () => {
      resolve(data);
    });
    process.stdin.on('error', (err) => {
      reject(err);
    });
  });
}

/**
 * 执行验证并输出结果
 * @param {string} content MDX 内容
 */
async function runValidation(content) {
  if (!content) {
    console.error(JSON.stringify({ success: false, error: 'No MDX content provided' }));
    process.exit(1);
  }

  try {
    const result = await validateMdx(content);
    if (result.success) {
      console.log('OK');
      process.exit(0);
    } else {
      console.error(JSON.stringify(result));
      process.exit(1);
    }
  } catch (error) {
    console.error(JSON.stringify({ success: false, error: error.message || 'Unknown error' }));
    process.exit(1);
  }
}

// 判断是否使用 stdin 模式
const useStdin = process.argv.includes('--stdin');

if (useStdin) {
  // 从标准输入读取内容
  readFromStdin().then((content) => {
    runValidation(content);
  }).catch((error) => {
    console.error(JSON.stringify({ success: false, error: error.message || 'Failed to read stdin' }));
    process.exit(1);
  });
} else {
  // 从命令行参数读取内容
  const content = process.argv[2] || '';
  runValidation(content);
}
